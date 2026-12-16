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
func TestRollback(t *testing.T) {
	d := t.TempDir()
	name := filepath.Join(d, "mock")
	if e := os.WriteFile(name, nil, 0600); e != nil {
		t.Fatal(e)
	}
	edits := []change{{"mock", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", []byte("new")}}
	if e := applyUpdate(context.Background(), d, edits, func() error { return context.Canceled }); e == nil {
		t.Fatal("commit error swallowed")
	}
	if b, e := os.ReadFile(name); e != nil || len(b) != 0 {
		t.Fatal("rollback failed")
	}
	if e := applyUpdate(context.Background(), d, edits, func() error { return nil }); e != nil {
		t.Fatal(e)
	}
	if b, e := os.ReadFile(name); e != nil || string(b) != "new" {
		t.Fatal("file not updated")
	}
	edits[0].data = []byte("unexpected")
	if e := applyUpdate(context.Background(), d, edits, func() error { return nil }); e == nil {
		t.Fatal("overwrote unexpected file")
	}
}
