package main

import (
	"archive/zip"
	"context"
	"crypto/sha256"
	_ "embed"
	"fmt"
	"io"
	"net/http"
	"os"
	"path/filepath"
	"strings"
	"time"
)

const archive = "VREEL-23-Soft-win-x64.zip"
const url = "https://raw.githubusercontent.com/ksacsa/VREEL-23/1313df3e160e100cdcb91a07f8f4184a1ea3160c/" + archive
const digest = "5ce0dc4f069f485a24b229a3de24aab4fee20fa349d4f1eb7e4cb0abbf23af2c"
const size = 80864661

//go:embed files.txt
var files string

type progress func(string, int)

func fetch(ctx context.Context, src, dst string, update progress) error {
	req, e := http.NewRequestWithContext(ctx, "GET", src, nil)
	if e != nil {
		return e
	}
	res, e := (&http.Client{Timeout: 15 * time.Minute}).Do(req)
	if e != nil {
		return e
	}
	defer res.Body.Close()
	if res.StatusCode != 200 {
		return fmt.Errorf("HTTP %d", res.StatusCode)
	}
	f, e := os.OpenFile(dst, os.O_CREATE|os.O_TRUNC|os.O_WRONLY, 0600)
	if e != nil {
		return e
	}
	defer f.Close()
	buf := make([]byte, 128*1024)
	total, last := 0, -1
	for {
		n, err := res.Body.Read(buf)
		if n > 0 {
			total += n
			if total > size {
				return fmt.Errorf("размер ответа больше ожидаемого")
			}
			if _, e = f.Write(buf[:n]); e != nil {
				return e
			}
			p := total * 76 / size
			if p != last {
				update(fmt.Sprintf("Загрузка   ·   %.1f из 77.1 МБ", float64(total)/1048576), p)
				last = p
			}
		}
		if err == io.EOF {
			break
		}
		if err != nil {
			return err
		}
	}
	if total != size {
		return io.ErrUnexpectedEOF
	}
	return f.Sync()
}
func unpack(ctx context.Context, path, dst string, update progress) error {
	update("Проверка SHA-256", 77)
	f, e := os.Open(path)
	if e != nil {
		return e
	}
	defer f.Close()
	h := sha256.New()
	n, e := io.Copy(h, io.LimitReader(f, size+1))
	if e != nil {
		return e
	}
	if n != size || fmt.Sprintf("%x", h.Sum(nil)) != digest {
		return fmt.Errorf("неверная контрольная сумма ZIP")
	}
	z, e := zip.NewReader(f, n)
	if e != nil {
		return e
	}
	for i, item := range z.File {
		if ctx.Err() != nil {
			return ctx.Err()
		}
		if item.FileInfo().IsDir() {
			continue
		}
		name := filepath.FromSlash(item.Name)
		if !filepath.IsLocal(name) || !item.Mode().IsRegular() {
			return fmt.Errorf("некорректная запись ZIP")
		}
		out := filepath.Join(dst, name)
		if e = os.MkdirAll(filepath.Dir(out), 0755); e != nil {
			return e
		}
		if e = expand(item, out); e != nil {
			return e
		}
		if i%10 == 0 {
			update("Установка файлов", 78+19*i/len(z.File))
		}
	}
	return nil
}
func expand(entry *zip.File, path string) error {
	r, e := entry.Open()
	if e != nil {
		return e
	}
	defer r.Close()
	out, e := os.OpenFile(path, os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0600)
	if e != nil {
		return e
	}
	_, e = io.Copy(out, r)
	closeErr := out.Close()
	if e != nil {
		return e
	}
	return closeErr
}

// Remove only files shipped in this build. Never traverse the user's profile.
func removePayload(dir string) error {
	root, e := os.OpenRoot(dir)
	if e != nil {
		return e
	}
	defer root.Close()
	dirs := map[string]bool{}
	for _, rel := range strings.Fields(files) {
		name := filepath.FromSlash(rel)
		if e = root.Remove(name); e != nil && !os.IsNotExist(e) {
			return e
		}
		if d := filepath.Dir(name); d != "." {
			dirs[d] = true
		}
	}
	for d := range dirs {
		_ = root.Remove(d)
	}
	return nil
}
