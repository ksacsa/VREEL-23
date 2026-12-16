package main

import (
	"context"
	"fmt"
	"golang.org/x/sys/windows"
	"golang.org/x/sys/windows/registry"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"strings"
	"syscall"
	"time"
	"unsafe"
)

const key = `Software\Microsoft\Windows\CurrentVersion\Uninstall\VREEL23Soft`
const title = "VREEL 23 Soft"
const setup = "VREEL-Setup.exe"
const app = "VREEL.exe"

var dir, self string

func ptr(s string) *uint16     { p, _ := windows.UTF16PtrFromString(s); return p }
func addr[T any](p *T) uintptr { return uintptr(unsafe.Pointer(p)) }
func exists(path string) bool  { _, e := os.Stat(path); return e == nil }
func registered() bool {
	k, e := registry.OpenKey(registry.CURRENT_USER, key, registry.QUERY_VALUE)
	if e != nil {
		return false
	}
	defer k.Close()
	loc, _, _ := k.GetStringValue("InstallLocation")
	return strings.EqualFold(loc, dir)
}
func install(ctx context.Context, update progress) error {
	if exists(dir) {
		if registered() && exists(filepath.Join(dir, app)) {
			return integrate()
		}
		return fmt.Errorf("папка установки уже занята. Проверьте %s", dir)
	}
	parent := filepath.Dir(dir)
	if e := os.MkdirAll(parent, 0755); e != nil {
		return e
	}
	stage, e := os.MkdirTemp(parent, ".vreel-")
	if e != nil {
		return e
	}
	defer os.RemoveAll(stage)
	payload := filepath.Join(stage, "app")
	path := filepath.Join(filepath.Dir(self), archive)
	if !exists(path) {
		path = filepath.Join(stage, "package.zip")
		for i := 0; i < 2; i++ {
			if i > 0 {
				update("Повторное подключение к GitHub", 0)
				select {
				case <-ctx.Done():
					return ctx.Err()
				case <-time.After(2 * time.Second):
				}
			}
			e = fetch(ctx, url, path, update)
			if e == nil {
				break
			}
		}
		if e != nil {
			return fmt.Errorf("не удалось скачать сборку. Проверьте подключение к GitHub.\n%w", e)
		}
	}
	if e = unpack(ctx, path, payload, update); e != nil {
		return e
	}
	if ctx.Err() != nil {
		return ctx.Err()
	}
	update("Создание ярлыков", 98)
	data, e := os.ReadFile(self)
	if e != nil {
		return e
	}
	if e = os.WriteFile(filepath.Join(payload, setup), data, 0600); e != nil {
		return e
	}
	if e = os.Rename(payload, dir); e != nil {
		return e
	}
	if e = integrate(); e != nil {
		if !registered() {
			_ = os.Rename(dir, payload)
		}
		return e
	}
	return nil
}
func links() []string {
	var paths []string
	for _, folder := range []*windows.KNOWNFOLDERID{windows.FOLDERID_Programs, windows.FOLDERID_Desktop} {
		if d, e := windows.KnownFolderPath(folder, 0x8000); e == nil {
			paths = append(paths, filepath.Join(d, title+".lnk"))
		}
	}
	return paths
}
func integrate() error {
	k, _, e := registry.CreateKey(registry.CURRENT_USER, key, registry.SET_VALUE)
	if e != nil {
		return e
	}
	defer k.Close()
	for n, v := range map[string]string{"DisplayName": title, "DisplayVersion": "8.4.0 Soft Preview 1", "InstallLocation": dir, "DisplayIcon": filepath.Join(dir, app), "UninstallString": `"` + filepath.Join(dir, setup) + `" /uninstall`} {
		if e = k.SetStringValue(n, v); e != nil {
			return e
		}
	}
	k.SetDWordValue("NoModify", 1)
	k.SetDWordValue("NoRepair", 1)
	k.SetDWordValue("EstimatedSize", 210000)
	for _, p := range links() {
		if e = shortcut(p); e != nil {
			return fmt.Errorf("программа установлена, но не создан ярлык %s. %w", p, e)
		}
	}
	return nil
}

type com struct{ v *[24]uintptr }

func (c *com) call(index int, a ...uintptr) uintptr {
	ret, _, _ := syscall.SyscallN(c.v[index], append([]uintptr{addr(c)}, a...)...)
	return ret
}
func shortcut(path string) error {
	runtime.LockOSThread()
	defer runtime.UnlockOSThread()
	ole := windows.NewLazySystemDLL("ole32.dll")
	hr, _, _ := ole.NewProc("CoInitializeEx").Call(0, 2)
	if int32(hr) < 0 {
		return fmt.Errorf("COM %x", hr)
	}
	defer ole.NewProc("CoUninitialize").Call()
	cls, _ := windows.GUIDFromString("{00021401-0000-0000-C000-000000000046}")
	iid, _ := windows.GUIDFromString("{000214F9-0000-0000-C000-000000000046}")
	ipf, _ := windows.GUIDFromString("{0000010b-0000-0000-C000-000000000046}")
	var link, persist *com
	hr, _, _ = ole.NewProc("CoCreateInstance").Call(addr(&cls), 0, 1, addr(&iid), addr(&link))
	if int32(hr) < 0 {
		return fmt.Errorf("ShellLink %x", hr)
	}
	defer link.call(2)
	target, wd, dest := ptr(filepath.Join(dir, app)), ptr(dir), ptr(path)
	defer runtime.KeepAlive(target)
	defer runtime.KeepAlive(wd)
	defer runtime.KeepAlive(dest)
	if int32(link.call(20, addr(target))) < 0 || int32(link.call(9, addr(wd))) < 0 || int32(link.call(0, addr(&ipf), addr(&persist))) < 0 {
		return fmt.Errorf("ShellLink")
	}
	defer persist.call(2)
	if h := persist.call(6, addr(dest), 1); int32(h) < 0 {
		return fmt.Errorf("Save %x", h)
	}
	return nil
}
func uninstall() error {
	if !registered() {
		return fmt.Errorf("установка не найдена")
	}
	if message("Удалить VREEL 23 Soft и его ярлыки?\nБиблиотека и настройки останутся на компьютере.", 0x24|0x100) != 6 {
		return nil
	}
	if active() {
		return fmt.Errorf("Сначала закройте VREEL, включая значок в трее. Программа не удалена.")
	}
	if e := removePayload(dir); e != nil {
		return fmt.Errorf("закройте VREEL и повторите удаление.\n%w", e)
	}
	for _, p := range links() {
		_ = os.Remove(p)
	}
	if e := os.Remove(filepath.Join(dir, setup)); e != nil && !os.IsNotExist(e) {
		return e
	}
	_ = os.Remove(dir)
	if e := registry.DeleteKey(registry.CURRENT_USER, key); e != nil {
		return e
	}
	message("VREEL удалён. Настройки и библиотека сохранены.", 64)
	return nil
}
func launch() error {
	cmd := exec.Command(filepath.Join(dir, app))
	cmd.Dir = dir
	return cmd.Start()
}

func active() bool {
	snap, e := windows.CreateToolhelp32Snapshot(windows.TH32CS_SNAPPROCESS, 0)
	if e != nil {
		return true
	}
	defer windows.CloseHandle(snap)
	var p windows.ProcessEntry32
	p.Size = uint32(unsafe.Sizeof(p))
	for err := windows.Process32First(snap, &p); err == nil; err = windows.Process32Next(snap, &p) {
		if strings.EqualFold(windows.UTF16ToString(p.ExeFile[:]), app) {
			return true
		}
	}
	return false
}
