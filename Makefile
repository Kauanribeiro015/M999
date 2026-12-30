.PHONY: all install uninstall test-install

all:
	dotnet build M999.csproj -c Release

# DESTDIR permite empacotar e testar sem alterar o sistema em uso.
export DESTDIR
install uninstall:
	bash Linux/sistema.sh $@

test-install:
	bash Tests/instalacao.sh
	bash Tests/udev-m999.sh
