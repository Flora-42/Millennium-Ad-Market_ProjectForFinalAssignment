#define UNICODE
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <wchar.h>
#include <string.h>
#include <io.h>
#define API __declspec(dllexport)
#define MAX_BLOB (16u * 1024u * 1024u)
#define MAX_DB   (160u * 1024u * 1024u)
#define MAX_ROWS 4096

typedef struct {
    int32_t id, width, height, active;
    wchar_t title[81], owner[65], category[41];
} Info;
typedef struct Node {
    Info ad;
    uint32_t length;
    unsigned char *pixels;
    struct Node *next;
} Node;

typedef struct { Node *head; } Store;

_Static_assert(sizeof(Info) == 392, "Info layout changed");
static const char magic[8] = {'A','D','W','A','L','L','0','1'};
static void dispose_node(Node *n) {
    if (n) { free(n->pixels); free(n); }
}

static int valid(const Info *a) {
    return a && a->id > 0 && a->id < INT32_MAX &&
        (a->active == 0 || a->active == 1) &&
        ((a->width == 468 && a->height == 60) ||
         (a->width == 234 && a->height == 60) ||
         (a->width == 120 && a->height == 90) ||
         (a->width == 300 && a->height == 120)) &&
        a->title[0] && a->owner[0] && a->category[0] &&
        wmemchr(a->title, 0, 81) && wmemchr(a->owner, 0, 65) &&
        wmemchr(a->category, 0, 41);
}
API Store *store_new(void) {
    return (Store *)calloc(1, sizeof(Store));
}

static Node *append_tail(Store *s, const Info *ad, const void *bytes, int length) {
    if (!s || !ad || !bytes || length <= 0) return NULL;
    Node *n = (Node *)calloc(1, sizeof(Node));
    if (!n) return NULL;
    n->pixels = (unsigned char *)malloc((size_t)length);
    if (!n->pixels) { free(n); return NULL; }
    n->ad = *ad;
    n->length = (uint32_t)length;
    memcpy(n->pixels, bytes, (size_t)length);
    n->next = NULL;
    if (!s->head) {
        s->head = n;
    } else {
        Node *cur = s->head;
        while (cur->next) cur = cur->next;
        cur->next = n;
    }
    return n;
}
API void store_free(Store *s) {
    if (!s) return;
    Node *cur = s->head;
    while (cur) {
        Node *next = cur->next;
        dispose_node(cur);
        cur = next;
    }
    free(s);
}

API int store_get(Store *s, int id, Info *out, void **bytes, int *len) {
    if (!s || !out) return 0;
    for (Node *n = s->head; n; n = n->next) {
        if (n->ad.id == id) {
            *out = n->ad;
            if (bytes) *bytes = n->pixels;
            if (len) *len = (int)n->length;
            return 1;
        }
    }
    return 0;
}
static int contains(const wchar_t *s, const wchar_t *q) {
    if (!*q) return 1;
    int len = (int)wcslen(q);
    for (; *s; s++) if (_wcsnicmp(s, q, len) == 0) return 1;
    return 0;
}

API int store_query(Store *s, const wchar_t *q, int state, int *ids, int cap) {
    if (!s || !q) return 0;
    int count = 0;
    wchar_t *end = NULL;
    long number = wcstol(q, &end, 10);
    int has_id = *q && end && !*end && number > 0 && number < INT32_MAX;
    for (Node *n = s->head; n; n = n->next) {
        if ((state < 0 || state == n->ad.active) &&
            (contains(n->ad.title, q) || contains(n->ad.owner, q) ||
             contains(n->ad.category, q) || (has_id && number == n->ad.id))) {
            if (count < cap) ids[count] = n->ad.id;
            count++;
        }
    }
    return count;
}

API void store_stats(Store *s, int *v) {
    if (!v) return;
    memset(v, 0, sizeof(int) * 6);
    if (!s) return;
    for (Node *n = s->head; n; n = n->next) {
        v[0]++;
        v[1] += n->ad.active;
        int i = n->ad.width == 468 ? 2 : n->ad.width == 234 ? 3 :
                n->ad.width == 120 ? 4 : 5;
        v[i]++;
    }
}
static int read_n(FILE *f, void *p, size_t n) { return fread(p, 1, n, f) == n; }
static int write_n(FILE *f, const void *p, size_t n) { return fwrite(p, 1, n, f) == n; }

static uint32_t hash_bytes(uint32_t h, const void *buf, size_t n) {
    const unsigned char *p = (const unsigned char *)buf;
    while (n--) h = (h ^ *p++) * 16777619u;
    return h;
}
static uint32_t check(Node *n) {
    return hash_bytes(hash_bytes(2166136261u, &n->ad, sizeof(Info)), n->pixels, n->length);
}
static const uint32_t record_extra = sizeof(Info) + 8;

API int store_save(Store *s, const wchar_t *path) {
    if (!s || !path) return 0;
    uint32_t count = 0;
    uint64_t total = 12;
    for (Node *n = s->head; n; n = n->next) { count++; total += record_extra + n->length; }
    if (total > MAX_DB || count > MAX_ROWS) return 0;
    size_t chars = wcslen(path) + 64;
    wchar_t *tmp = (wchar_t *)calloc(chars, sizeof(wchar_t));
    if (!tmp) return 0;
    swprintf(tmp, chars, L"%ls.%lu.%llu.tmp", path,
             GetCurrentProcessId(), (unsigned long long)GetTickCount64());
    FILE *f = _wfopen(tmp, L"wbx");
    if (!f) { free(tmp); return 0; }
    int ok = write_n(f, magic, 8) && write_n(f, &count, 4);
    for (Node *n = s->head; ok && n; n = n->next) {
        uint32_t hash = check(n);
        ok = write_n(f, &n->ad, sizeof(Info)) && write_n(f, &n->length, 4) &&
             write_n(f, &hash, 4) && write_n(f, n->pixels, n->length);
    }
    if (ok) ok = fflush(f) == 0 && _commit(_fileno(f)) == 0;
    if (fclose(f) != 0) ok = 0;
    if (ok) ok = MoveFileExW(tmp, path, MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH) != 0;
    if (!ok) DeleteFileW(tmp);
    free(tmp);
    return ok;
}

API Store *store_load(const wchar_t *path) {
    if (!path) return NULL;
    FILE *f = _wfopen(path, L"rb");
    if (!f) return NULL;
    __int64 size = _filelengthi64(_fileno(f));
    char header[8];
    uint32_t count = 0;
    Store *s = store_new();
    int ok = s && size >= 12 && size <= MAX_DB &&
             read_n(f, header, 8) && !memcmp(header, magic, 8) &&
             read_n(f, &count, 4) && count <= MAX_ROWS;
    for (uint32_t i = 0; ok && i < count; i++) {
        Node *n = (Node *)calloc(1, sizeof(Node));
        uint32_t expected = 0;
        ok = n && read_n(f, &n->ad, sizeof(Info)) && valid(&n->ad) &&
             read_n(f, &n->length, 4) && n->length > 0 && n->length <= MAX_BLOB &&
             read_n(f, &expected, 4);
        if (ok) {
            n->pixels = (unsigned char *)malloc(n->length);
            ok = n->pixels && read_n(f, n->pixels, n->length) && check(n) == expected;
        }
        if (ok) append_tail(s, &n->ad, n->pixels, (int)n->length);
        dispose_node(n);
    }
    if (ok) ok = fgetc(f) == EOF && !ferror(f);
    fclose(f);
    if (!ok) { store_free(s); return NULL; }
    return s;
}
API int store_change(Store *s, int op, const Info *ad,
                     const void *bytes, int length, const wchar_t *path) {
    if (!s || !ad || op < 0 || op > 2) return 0;

    Node *prev = NULL, *cur = s->head;
    while (cur && cur->ad.id != ad->id) { prev = cur; cur = cur->next; }
    Node *old = cur;

    if ((op == 0 && old) || (op != 0 && !old)) return 0;

    Node *fresh = NULL;
    if (op != 2) {
        if (!valid(ad) || !bytes || length <= 0 || (unsigned)length > MAX_BLOB) return 0;
        fresh = (Node *)calloc(1, sizeof(Node));
        if (!fresh) return 0;
        fresh->pixels = (unsigned char *)malloc((size_t)length);
        if (!fresh->pixels) { free(fresh); return 0; }
        fresh->ad = *ad;
        fresh->length = (uint32_t)length;
        memcpy(fresh->pixels, bytes, (size_t)length);
        fresh->next = old ? old->next : NULL;
    }

    Node **slot = prev ? &prev->next : &s->head;
    Node *saved = *slot;
    *slot = fresh ? fresh : (old ? old->next : NULL);

    if (path && !store_save(s, path)) {
        *slot = saved;
        dispose_node(fresh);
        return 0;
    }
    dispose_node(old);
    return 1;
}


