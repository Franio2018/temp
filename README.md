# Ghost Scraper (CTF) – notatki robocze

## Stan
- Zebrane: dwa fragmenty `robots.txt` (wklejone ręcznie).
- Drugi fragment jest zaszyfrowany szyfrem Cezara (+3); dekoder działa.
- Flag na razie brak. Żadne zapytania do portalu nie były wysyłane z tego projektu.

## Pliki
- `data/robots-1-plain.txt` – fragment jawny
- `data/robots-2-encoded.txt` – fragment zaszyfrowany
- `data/robots-2-decoded.txt` – wynik dekodera
- `src/RobotsDecoder` – dekoder w C#

```
dotnet run --project src/RobotsDecoder -- data/robots-2-encoded.txt
```

## Tropy
1. `/archive/` – według komentarza część rekordów nie jest już linkowana.
2. `/archive/private/` – występuje tylko w regule dla `SearchBot`.
3. Dokumentacja API może być nieaktualna.
4. `sitemap.xml` – do porównania z linkami na stronie.

Odszyfrowane ścieżki przypominają `robots.txt` LinkedIna. To hipoteza; trzeba
porównać listę z oryginałem i sprawdzić różnice. Nietypowe fragmenty:
`amyry`, `upgate`, `memberbending`, `iweReconnectAction`, `xdooro`,
`enterprse-jobs`, `emain`, `unsucscribe` oraz spacje w `ne twork`, `ne ws`,
`ex ternalApply`, `ex tensions`. Mogą to być wskazówki, literówki albo ślady kopiowania.

## Zasady
- Nie skanować prawdziwego LinkedIna; tylko hosty wskazane przez organizatora.
- `robots.txt` blokuje ClaudeBot, Claude-Web i Claude-User (`Disallow: /`).
  Do wyjaśnienia z organizatorem, czy dotyczy to uczestników korzystających z AI.
- `/admin/` i `/internal/` mogą być honeypotami – najpierw sprawdzić regulamin.

## Do ustalenia
- Prawdziwy adres (`portal.example.test` używa zarezerwowanej domeny `.test`)
- Regulamin, limit zapytań, format flagi
- Czy oba fragmenty pochodzą z tego samego pliku
