package main

import (
	"context"
	"fmt"
	"golang.org/x/sys/windows"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"strings"
	"sync"
	"syscall"
	"unsafe"
)

var u = windows.NewLazySystemDLL("user32.dll")
var g = windows.NewLazySystemDLL("gdi32.dll")
var hwnd, btn, instance uintptr
var dpi = 96
var fonts [4]uintptr
var state struct {
	sync.Mutex
	line    string
	percent int
	err     error
}
var busy, closing bool
var cancel context.CancelFunc
var installed bool

type rect struct{ l, t, r, b int32 }
type wc struct {
	style                      uint32
	fn                         uintptr
	ce, we                     int32
	instance, icon, cursor, bg uintptr
	menu, class                *uint16
}
type msg struct {
	hwnd uintptr
	id   uint32
	w, l uintptr
	time uint32
	x, y int32
	priv uint32
}

func user(n string, a ...uintptr) uintptr { r, _, _ := u.NewProc(n).Call(a...); return r }
func gd(n string, a ...uintptr) uintptr   { r, _, _ := g.NewProc(n).Call(a...); return r }
func message(s string, style uintptr) uintptr {
	return user("MessageBoxW", hwnd, addr(ptr(s)), addr(ptr("VREEL 23  ·  Установка")), style)
}
func scale(n int) int  { return (n*dpi + 48) / 96 }
func px(n int) uintptr { return uintptr(scale(n)) }
func box(x, y, w, h int) rect {
	return rect{int32(scale(x)), int32(scale(y)), int32(scale(x + w)), int32(scale(y + h))}
}
func color(h uintptr, r rect, rgb uintptr) {
	b := gd("CreateSolidBrush", rgb)
	user("FillRect", h, addr(&r), b)
	gd("DeleteObject", b)
}
func text(h uintptr, x, y, w, height int, s string, font int, rgb, align uintptr) {
	r := box(x, y, w, height)
	old := gd("SelectObject", h, fonts[font])
	gd("SetBkMode", h, 1)
	gd("SetTextColor", h, rgb)
	user("DrawTextW", h, addr(ptr(s)), 0xffffffff, addr(&r), align|0x800|0x20|4|0x8000)
	gd("SelectObject", h, old)
}
func paint(h uintptr) {
	state.Lock()
	line, p := state.line, state.percent
	state.Unlock()
	color(h, box(0, 0, 500, 304), 0x291e18)
	text(h, 30, 19, 250, 27, "V R E E L    /    2 3", 1, 0xffb6a8, 0)
	text(h, 260, 19, 210, 27, "FLOW    •    WINDOWS x64", 0, 0xcebba8, 2)
	heading := "Установка VREEL"
	if busy {
		heading = "Устанавливаем VREEL"
	} else if upgrading {
		heading = "Обновление VREEL"
		if line == "" {
			line = "Soft Preview 1   →   Flow Preview 2"
		}
	} else if installed {
		line = "Установленная версия    ·    Flow Preview 2"
		heading = "VREEL уже установлен"
	}
	text(h, 30, 59, 445, 44, heading, 2, 0xfffaf4, 0)
	if line == "" {
		line = "Лаунчер и .NET 10    ·    77 МБ"
	}
	text(h, 31, 110, 440, 28, line, 3, 0xe9d5bf, 0)
	color(h, box(32, 153, 436, 5), 0x493729)
	if p > 0 {
		color(h, box(32, 153, 436*p/100, 5), 0xffb6a8)
	}
	sub := "Ярлыки на рабочем столе и в меню «Пуск»"
	if upgrading {
		sub = "Библиотека и настройки сохранятся."
	}
	if busy {
		sub = "После установки лаунчер откроется сам."
	}
	text(h, 31, 171, 438, 27, sub, 0, 0xcebba8, 0)
}
func drawButton(h uintptr, r rect, flags uint32) {
	color(h, r, 0x291e18)
	bg := uintptr(0xffb6a8)
	if flags&1 != 0 {
		bg = 0xe6a66f
	}
	b := gd("CreateSolidBrush", bg)
	old := gd("SelectObject", h, b)
	pen := gd("SelectObject", h, gd("GetStockObject", 8))
	gd("RoundRect", h, 0, 0, px(438), px(51), px(24), px(24))
	gd("SelectObject", h, old)
	gd("SelectObject", h, pen)
	gd("DeleteObject", b)
	label := "Установить"
	if upgrading {
		label = "Обновить"
	}
	if installed {
		label = "Открыть VREEL"
	}
	if busy {
		label = "Отменить"
	}
	if closing {
		label = "Завершаем…"
	}
	text(h, 0, 0, 438, 51, label, 1, 0x321f10, 1)
}
func update(s string, p int) {
	state.Lock()
	state.line = s
	state.percent = p
	state.Unlock()
	user("PostMessageW", hwnd, 0x8010, 0, 0)
}
func click() {
	if busy {
		state.Lock()
		committing := state.percent >= 98
		state.Unlock()
		if committing {
			return
		}
		closing = true
		cancel()
		user("InvalidateRect", btn, 0, 1)
		return
	}
	if installed {
		finish()
		return
	}
	busy = true
	user("InvalidateRect", btn, 0, 1)
	ctx, c := context.WithCancel(context.Background())
	cancel = c
	update("Подключаемся к GitHub", 0)
	go func() {
		err := install(ctx, update)
		state.Lock()
		state.err = err
		state.Unlock()
		user("PostMessageW", hwnd, 0x8011, 0, 0)
	}()
}
func finish() {
	if e := launch(); e != nil {
		message("Не удалось открыть VREEL.\n"+e.Error(), 16)
	}
	user("DestroyWindow", hwnd)
}
func proc(h uintptr, m uint32, w, l uintptr) uintptr {
	switch m {
	case 2:
		user("PostQuitMessage", 0)
		return 0
	case 0x10:
		if busy {
			if !closing {
				click()
			}
		} else {
			user("DestroyWindow", h)
		}
		return 0
	case 0x111:
		if w == 1 {
			click()
		}
		return 0
	case 0x14:
		return 1
	case 0x0f:
		var ps [16]uintptr
		dc := user("BeginPaint", h, addr(&ps))
		paint(dc)
		user("EndPaint", h, addr(&ps))
		return 0
	case 0x2b:
		data := (*struct {
			typ, id, item, action, flags uint32
			child, dc                    uintptr
			bounds                       rect
			data                         uintptr
		})(unsafe.Pointer(l))
		drawButton(data.dc, data.bounds, data.flags)
		return 1
	case 0x8010:
		user("InvalidateRect", h, 0, 0)
		return 0
	case 0x8011:
		state.Lock()
		err := state.err
		state.Unlock()
		busy = false
		cancel()
		if closing {
			user("DestroyWindow", h)
			return 0
		}
		if err != nil {
			message("Установка не завершена.\n"+err.Error(), 16)
			update("Можно повторить установку", 0)
			user("InvalidateRect", btn, 0, 1)
		} else {
			finish()
		}
		return 0
	}
	return user("DefWindowProcW", h, uintptr(m), w, l)
}
func start() error {
	base, e := windows.KnownFolderPath(windows.FOLDERID_LocalAppData, 0)
	if e != nil {
		return e
	}
	dir = filepath.Join(base, "Programs", title)
	self, e = os.Executable()
	if e != nil {
		return e
	}
	if len(os.Args) == 2 && os.Args[1] == "/uninstall" {
		if strings.EqualFold(filepath.Clean(self), filepath.Join(dir, setup)) {
			temp, e := os.MkdirTemp("", "VreelRemove-")
			if e != nil {
				return e
			}
			copyPath := filepath.Join(temp, setup)
			body, e := os.ReadFile(self)
			if e != nil {
				return e
			}
			if e = os.WriteFile(copyPath, body, 0600); e != nil {
				return e
			}
			return exec.Command(copyPath, "/uninstall").Start()
		}
		return uninstall()
	}
	mutex, e := windows.CreateMutex(nil, false, ptr(`Local\VreelSoftInstaller23`))
	if e != nil {
		return fmt.Errorf("Установщик уже открыт или недоступен. %w", e)
	}
	defer windows.CloseHandle(mutex)
	installed = registered() && exists(filepath.Join(dir, app))
	upgrading = installed && !current()
	installed = installed && !upgrading
	instance, _, _ = windows.NewLazySystemDLL("kernel32.dll").NewProc("GetModuleHandleW").Call(0)
	dc := user("GetDC", 0)
	dpi = int(gd("GetDeviceCaps", dc, 88))
	user("ReleaseDC", 0, dc)
	for i, size := range []int{14, 17, 30, 16} {
		weight := uintptr(400)
		if i == 1 || i == 2 {
			weight = 600
		}
		fonts[i] = gd("CreateFontW", uintptr(-scale(size)), 0, 0, 0, weight, 0, 0, 0, 1, 0, 0, 5, 0, addr(ptr("Segoe UI")))
	}
	name := ptr("VreelSoftSetup")
	c := wc{fn: syscall.NewCallback(proc), instance: instance, icon: user("LoadIconW", instance, 1), cursor: user("LoadCursorW", 0, 32512), class: name}
	if user("RegisterClassW", addr(&c)) == 0 {
		return fmt.Errorf("RegisterClass")
	}
	const style = 0x00ca0000 | 0x02000000
	r := box(0, 0, 500, 304)
	user("AdjustWindowRect", addr(&r), style, 0)
	width, height := uintptr(r.r-r.l), uintptr(r.b-r.t)
	hwnd = user("CreateWindowExW", 0, addr(name), addr(ptr("VREEL 23 Soft")), style, (user("GetSystemMetrics", 0)-width)/2, (user("GetSystemMetrics", 1)-height)/2, width, height, 0, 0, instance, 0)
	if hwnd == 0 {
		return fmt.Errorf("CreateWindow")
	}
	btn = user("CreateWindowExW", 0, addr(ptr("BUTTON")), addr(ptr("Установить")), 0x5001000b, px(31), px(222), px(438), px(51), hwnd, 1, instance, 0)
	if btn == 0 {
		return fmt.Errorf("Button")
	}
	user("ShowWindow", hwnd, 5)
	user("SetFocus", btn)
	var m msg
	for int32(user("GetMessageW", addr(&m), 0, 0, 0)) > 0 {
		if m.id == 256 && (m.w == 13 || m.w == 27) {
			if m.w == 27 {
				user("SendMessageW", hwnd, 16, 0, 0)
			} else if !busy {
				click()
			}
			continue
		}
		user("TranslateMessage", addr(&m))
		user("DispatchMessageW", addr(&m))
	}
	return nil
}
func main() {
	runtime.LockOSThread()
	if e := start(); e != nil {
		message(e.Error(), 16)
	}
}
