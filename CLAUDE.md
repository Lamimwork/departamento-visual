# CLAUDE.md — visual-department

A personal visualization study. It is not a work tool.

- **Language**: everything in this repository is written in English: the text on the pages, comments, docs, example data and commit messages. Names of functions, variables, CSS classes and element ids are in Portuguese and stay that way; do not rename them. Reply to the maintainer in Brazilian Portuguese.
- **One data model, two ways of seeing it**: `campus/` and `panorama/` show the same `data/example.json` (`nodes` and `links` in both; `today`, `where` and `done` only in the campus; `core` and `dates` only in the panorama). The ids and the names are the same in both pages.
- **Single HTML file, no library**: each page is an `index.html` with the code and an embedded copy of the example data. If `example.json` changes, the embedded copy changes, and the other way round.
- **Two languages, one code**: the pages are written in English. A `PT` table at the top of the engine holds the Portuguese of every piece of text the page shows; `tr('English text')` and `traduzPagina()` look it up when the data says `"lang": "pt"` or the address has `?lang=pt`. New text on a page gets its `PT` entry in the same change. The page never translates the data itself.
- **Never real data here**: no real name of an institution, person, branch, system, campaign or domain, in data, ids, comments, labels or titles. The organization is the "Example NGO"; the people are Ana, Bruno, Caio, Dora and Claude.
- **Before pushing**: check the script syntax with `node --check` and open the page through `py -3 -m http.server` (a background tab does not draw), with no error in the console. Open it with `?lang=pt` too.
- **Data of whoever uses it (panorama only)**: the person brings a `my-data.json` and the page shows it in place of the example. Each thing lives in one place only:
  - the rules of the file, in `confereDados`, inside `panorama/index.html`, between the marks `check:start` and `check:end`; `adapt/check.mjs` reads that stretch and has no copy of it;
  - the guide for the AI assistant, in `adapt/guide.txt`; the page fetches it when it is time to copy and does not embed it. If a rule changes in `confereDados`, the guide changes with it;
  - what exists only on the public page (the welcome, the arrival of the file) sits between the marks `public version only` and in the last `<script>`.
- **Tour and screensaver**: the tour (P key) belongs to the panorama engine. `screensaver/` only hosts the page in a WebView2 and agrees with it through two variables: `window.PANORAMA_PROTETOR` and `window.PANORAMA_DADOS_B64`. `Screensaver.cs` is C# 5 (the compiler that ships with Windows); `build.ps1` runs on PowerShell 5.1 and is kept in UTF-8 with BOM. Never run the `.scr` full screen to test it: use `/shot` and `/window`, as `screensaver/README.md` says.
- `my-data*.json`, `screensaver/packages/` and `*.scr` do not go into the repository (`.gitignore`).
