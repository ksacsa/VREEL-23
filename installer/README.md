# Установщик VREEL 23 Soft

Установка в `%LOCALAPPDATA%\Programs\VREEL 23 Soft` для текущего пользователя. Профиль хранится отдельно в `%LOCALAPPDATA%\VREEL`. Этот установщик загружает только Soft Preview 1. Повторный запуск открывает установленную версию.

Для установки без сети положите рядом с установщиком [архив сборки](https://raw.githubusercontent.com/ksacsa/VREEL-23/1313df3e160e100cdcb91a07f8f4184a1ea3160c/VREEL-23-Soft-win-x64.zip) с исходным именем. При несовпадении SHA-256 установка остановится. Переместите повреждённый архив из папки и повторите попытку с доступом к GitHub.

## Сборка

В каталоге installer с Go 1.26.12, Bash и доступом к Go Modules выполните

```bash
go install github.com/tc-hib/go-winres@v0.3.3
"$(go env GOPATH)/bin/go-winres" make --arch amd64
GOOS=windows GOARCH=amd64 go build -trimpath -ldflags="-s -w -H windowsgui" -o VREEL-Setup.exe .
VREEL_ZIP=/path/to/VREEL-23-Soft-win-x64.zip go test -v
```

При смене версии обновите URL, размер и SHA-256 в package.go и список файлов в files.txt. Список используется для удаления. Временная копия деинсталлятора может остаться в системном каталоге временных файлов.
