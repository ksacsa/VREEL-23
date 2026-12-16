package main

import (
	"context"
	_ "embed"
	"fmt"
	"golang.org/x/sys/windows/registry"
	"os"
)

//go:embed payload/VREEL.dll
var ui []byte

//go:embed payload/Vreel.Soft.dll
var layout []byte

const version = "8.4.0 Flow Preview 2"

var upgrading bool

func current() bool {
	k, e := registry.OpenKey(registry.CURRENT_USER, key, registry.QUERY_VALUE)
	if e != nil {
		return false
	}
	defer k.Close()
	v, _, _ := k.GetStringValue("DisplayVersion")
	return v == version
}
func upgrade(ctx context.Context, progress progress) error {
	if active() {
		return fmt.Errorf("сначала закройте VREEL, включая значок в трее")
	}
	progress("Проверка установленной версии", 25)
	exe, e := os.ReadFile(self)
	if e != nil {
		return e
	}
	changes := []change{
		{"VREEL.dll", "1f11ba113952cb41a90bfe53dffa68f8f02075c44a5b323e259eb84ee2efbcfe", ui},
		{"Vreel.Soft.dll", "6d1f274726e0970a34362ed33f0af3638d31731806b1bbbac66244a70a45393b", layout},
		{setup, "324b49bc8f8b1d5beddc666e70f5ca441f6af8a238e23d468d716350bb0a5c01", exe},
	}
	progress("Обновление интерфейса", 98)
	return applyUpdate(ctx, dir, changes, func() error {
		k, e := registry.OpenKey(registry.CURRENT_USER, key, registry.SET_VALUE)
		if e != nil {
			return e
		}
		defer k.Close()
		return k.SetStringValue("DisplayVersion", version)
	})
}
