static int read_n(FILE*f,void*p,size_t n){
return fread(p,1,n,f)==n;
}
static uint32_t hash_bytes(uint32_t h, const void *buf, size_t n){
    const unsigned char *p = buf;
    while (n--) h = (h ^ *p++) * 16777619u;
    return h;
}
static uint32_t check(Node *n){
    return hash_bytes(hash_bytes(2166136261u, &n->ad, sizeof(Info)), n->pixels, n->length);
}
API Store *store_load(const wchar_t *path){
	FILE *f=_wfopen(path,L"rb");
	if(!f)return NULL;
	_int64 size=_filelengthi64(_fileno(f));
	char header[8];
	uint32_t count=0;
	Store *s= store_new();
	int ok = s && size >= 12 && size <= MAX_DB
          && read_n(f, header, 8) && !memcmp(header, magic, 8)
          && read_n(f, &count, 4) && count <= MAX_ROWS;\
		      Node **tail = s ? &s->head : NULL;
    for (uint32_t i = 0; ok && i < count; i++) {
        Node *n = calloc(1, sizeof(Node));
        uint32_t expected = 0;
        ok = n && read_n(f, &n->ad, sizeof(Info)) && valid(&n->ad)
          && !*locate(s, n->ad.id)
          && read_n(f, &n->length, 4) && n->length > 0 && n->length <= MAX_BLOB
          && read_n(f, &expected, 4);
        if (ok) {
            n->pixels = malloc(n->length);
            ok = n->pixels && read_n(f, n->pixels, n->length) && check(n) == expected;
        }
        if (ok) { *tail = n; tail = &n->next; }
        else dispose_node(n);
    }
        if (ok) ok = fgetc(f) == EOF && !ferror(f);
    fclose(f);
    if (!ok) { store_free(s); return NULL; }
    return s;
}
API int store_save(Store *s, const wchar_t *path){(void)s;(void)path;return 0;}