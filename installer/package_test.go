package main

import (
	"context"
	"net/http"
	"net/http/httptest"
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func ignore(string, int) {}
func TestRejectInvalid(t *testing.T) {
	base := t.TempDir()
	p := filepath.Join(base, "bad.zip")
	dest := filepath.Join(base, "app")
	if err := os.WriteFile(p, []byte("truncated"), 0600); err != nil {
		t.Fatal(err)
	}
	if e := unpack(context.Background(), p, dest, ignore); e == nil {
		t.Fatal("invalid package accepted")
	}
	if _, e := os.Stat(dest); !os.IsNotExist(e) {
		t.Fatal("files extracted")
	}
}
func TestPartial(t *testing.T) {
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) { w.Write([]byte("truncated")) }))
	defer s.Close()
	if e := fetch(context.Background(), s.URL, filepath.Join(t.TempDir(), "out"), ignore); e == nil {
		t.Fatal("incomplete download")
	}
}
func TestCancel(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	if e := fetch(ctx, url, filepath.Join(t.TempDir(), "out"), ignore); e == nil {
		t.Fatal("ignored cancel")
	}
}
func TestOffline(t *testing.T) {
	p := os.Getenv("VREEL_ZIP")
	if p == "" {
		t.Skip("set VREEL_ZIP")
	}
	d := t.TempDir()
	if e := unpack(context.Background(), p, d, ignore); e != nil {
		t.Fatal(e)
	}
	for _, name := range strings.Fields(files) {
		if _, e := os.Stat(filepath.Join(d, name)); e != nil {
			t.Fatal(e)
		}
	}
	other := filepath.Join(d, "mine.txt")
	if e := os.WriteFile(other, []byte("keep"), 0600); e != nil {
		t.Fatal(e)
	}
	if e := removePayload(d); e != nil {
		t.Fatal(e)
	}
	entries, e := os.ReadDir(d)
	if e != nil || len(entries) != 1 || entries[0].Name() != "mine.txt" {
		t.Fatal(e, entries)
	}
}
