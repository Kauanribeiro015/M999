# C# na prática com a bateria do M999

O mouse saiu da mesa e foi para a base. Primeiro mudou o indicador de carga. Pouco depois, a porcentagem subiu um ponto. Vamos acompanhar o que o programa fez com essas duas informações.

| Teste no CachyOS | Hora local | Percentual | Carregando |
| --- | --- | --- | --- |
| Mouse na mesa | 16h29min02s | 88% | `false` |
| Mouse na base | 16h29min42s | 88% | `true` |
| Nova consulta na base | 16h31min02s | 89% | `true` |

Essas foram respostas do receptor físico de 2,4 GHz, revisão 0104. O percentual é a estimativa que o receptor forneceu durante o teste. O Linux não ofereceu uma leitura separada para comparação.

## 1. Do clique à resposta

Na janela de diagnóstico, marcar **Este USB é do meu M999 Ultra** confirma qual receptor usar. Outros aparelhos podem compartilhar o código USB. A consulta só acontece ao clicar em **Consultar** ou apertar **F7**.

Em [UsbWindow.axaml.cs](Usb/UsbWindow.axaml.cs), procure `ConferirAsync`. Um método é um bloco de código com um nome. O botão e a tecla chamam o mesmo método. O parâmetro `bateria` indica se ele deve consultar a bateria ou conferir os dados do dispositivo.

```csharp
await ConferirAsync(bateria: true);
```

Com `await`, esse método pode esperar pela resposta enquanto a janela continua atendendo o usuário. Em [SessaoUsb.cs](Usb/SessaoUsb.cs), `Task.Run` executa a comunicação com o receptor fora da parte do programa responsável por desenhar a janela.

## 2. Como o programa encontra o percentual

Abra [Linux/Bateria.cs](Linux/Bateria.cs) e procure `InterpretarBateria`. A resposta chega como uma sequência de bytes. Um byte guarda um número entre 0 e 255. A contagem das posições começa em zero.

| Posição | O que o programa procura |
| --- | --- |
| `dados[0]` | O relatório de número 4 |
| `dados[1]` e `dados[2]` | O número do pedido que acabou de sair |
| `dados[7]` | O estado da resposta, que precisa ser zero |
| `dados[8]` | O percentual, de 0 a 100 |
| `dados[9]` | O estado de recarga, com 0 para sem recarga e 1 ou 2 para carregando |

O método confere o tamanho e o cabeçalho antes de aceitar os valores. Assim, uma mensagem de outro pedido ou um valor de 101% fica de fora. Quando os dois campos finais valem zero, o receptor pode ter devolvido apenas uma cópia do pedido. O app espera uma resposta válida. Um sinal de recarga permite exibir até 0%. Se tudo estiver certo, ele executa esta linha.

```csharp
return new(dados[8], dados[9] is 1 or 2, DateTimeOffset.Now);
```

Leia da esquerda para a direita. O primeiro argumento é o percentual. O segundo é uma pergunta que resulta em `true` ou `false`. O terceiro registra o momento da leitura.

## 3. Uma leitura, três dados

Em [DispositivoUsb.cs](Usb/DispositivoUsb.cs), `CargaReceptor` é um `record`, um tipo que reúne dados relacionados. Aqui estão os tipos das três propriedades.

- `int Percentual` guarda um número inteiro.
- `bool Carregando` guarda uma resposta de sim ou não.
- `DateTimeOffset Hora` guarda data, hora e diferença em relação ao horário UTC.

O método novo `Resumo()` monta o texto para o diagnóstico, as preferências e a bandeja. A primeira linha escolhe o texto em português.

```csharp
string estado = Carregando ? "Carregando" : "Sem recarga";
```

O primeiro texto é escolhido quando a condição é verdadeira. O segundo é escolhido quando ela é falsa. Depois, o programa coloca o número e o estado na mesma frase.

```csharp
return $"{Percentual}% • {estado}";
```

O símbolo `$` permite colocar os valores das variáveis entre chaves. Com as leituras da tabela, o resultado passa de **88% • Sem recarga** para **88% • Carregando** e depois para **89% • Carregando**.

## 4. Por que uma leitura pode desaparecer

O tipo `int?` aceita um inteiro ou `null`. A diferença importa aqui. Zero é uma medição válida de bateria vazia. `null` significa que o programa não tem uma medição.

```csharp
public int? Percentual => BateriaReceptor?.Percentual ?? BateriaLinux;
```

O operador `?.` acessa o percentual se houver uma amostra do receptor. O operador `??` escolhe o valor do Linux se a primeira opção estiver ausente. Se ambas faltarem, o diagnóstico mostra **Não informada**.

Em [MonitorUsb.cs](Usb/MonitorUsb.cs), a varredura USB descarta a amostra ao completar dois minutos. A mesma regra vale para o texto do rodapé. O aplicativo espera um novo clique ou F7 para fazer outro pedido. Para consultar de novo em modo real, clique no ícone da bateria na tela principal.

## 5. Experimente sem o mouse

Em [Tests/TestesConexao.cs](Tests/TestesConexao.cs), procure `TestarF7`. O teste começa com 68% e `carregando = true`. Depois ele muda apenas `carregando` para `false`. Tente prever as duas mensagens antes de executar a suíte.

```bash
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-usb
```

Procure a linha **a recarga pode mudar sem alterar o percentual**. A resposta esperada passa de **68% • Carregando** para **68% • Sem recarga**. Em seguida, o teste adianta um relógio simulado em dois minutos e confere se o valor sumiu sem gerar outro pedido. Os testes usam respostas fictícias e não enviam comandos ao mouse.
