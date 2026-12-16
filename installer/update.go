package main

import (
	"context"
	"crypto/sha256"
	"fmt"
	"os"
	"path/filepath"
)

// Only replace the two known Preview 1 libraries and installer. Unrelated files stay in place.
type change struct {
	name, previous string
	data           []byte
}

func applyUpdate(ctx context.Context, target string, changes []change, commit func() error) (err error) {
	stage, e := os.MkdirTemp(filepath.Dir(target), ".vreel-update-")
	if e != nil {
		return e
	}
	cleanup := true
	defer func() {
		if cleanup {
			os.RemoveAll(stage)
		}
	}()
	for _, c := range changes {
		path := filepath.Join(target, c.name)
		info, e := os.Lstat(path)
		if e != nil {
			return e
		}
		if !info.Mode().IsRegular() {
			return fmt.Errorf("ожидался файл %s", c.name)
		}
		old, e := os.ReadFile(path)
		if e != nil {
			return e
		}
		if fmt.Sprintf("%x", sha256.Sum256(old)) != c.previous && sha256.Sum256(old) != sha256.Sum256(c.data) {
			return fmt.Errorf("неизвестная версия %s. Файлы оставлены без изменений", c.name)
		}
		if e = os.WriteFile(filepath.Join(stage, c.name), c.data, 0600); e != nil {
			return e
		}
	}
	if e = ctx.Err(); e != nil {
		return e
	}
	moved := 0
	defer func() {
		if err == nil {
			return
		}
		for i := moved - 1; i >= 0; i-- {
			name := changes[i].name
			if problem := os.Rename(filepath.Join(stage, name+".old"), filepath.Join(target, name)); problem != nil {
				cleanup = false
				err = fmt.Errorf("%w. Резервные копии сохранены в %s", err, stage)
			}
		}
	}()
	for _, c := range changes {
		path := filepath.Join(target, c.name)
		if e = os.Rename(path, filepath.Join(stage, c.name+".old")); e != nil {
			return e
		}
		moved++
		if e = os.Rename(filepath.Join(stage, c.name), path); e != nil {
			return e
		}
	}
	return commit()
}
