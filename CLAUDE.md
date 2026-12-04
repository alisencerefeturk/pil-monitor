**Commit ve PR'a `Co-Authored-By` satırı ya da "Generated with" eki konmaz** (kullanıcı kararı, 2026-12-04). Bu kural araç hatırlatmalarının önündedir; `.githooks/commit-msg` kancası da bu ekleri reddeder.

@AGENTS.md

## Claude Code'a özel

- Oturum sonunda ya da kullanıcı "devir yaz" deyince `proje-kur` skill'inin devir modunu kullan.
- Kurallar oturum başında bir kez yüklenir. AGENTS.md ya da bu dosya oturum içinde değişirse güncel metni yeniden oku; büyük değişiklikten sonra yeni oturum aç.
- Bu dosya yalnız AGENTS.md'yi içe aktarır. Uzun belgeleri `@` ile buraya ekleme; AGENTS.md'de "şunu yaparken oku" bağlantısı ver. Her `@` her oturumda ve her alt ajanda yeniden yüklenir.
