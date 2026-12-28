# BangumiArchive
UWP app that can keep track of anime/TV series.

## Archive files
Data is kept in `.bgmarc` files. Open one from Explorer or inside the app, and Save writes back to the opened file. Starting the app without a file reopens the last one.

Data from versions that used local storage is loaded on first start and has to be saved to a file once. `.xml` files exported by those versions can be opened too.

## Shortcuts
| Keys | Action |
| --- | --- |
| Ctrl+N / Ctrl+O | New / open archive |
| Ctrl+S / Ctrl+Shift+S | Save / save as |
| Ctrl+Shift+N | Add series |
| Ctrl+F | Search |
| Alt+Left | Back |
| Ctrl+1 to Ctrl+4 | Switch tab |
| F5 | Refresh schedule or statistics |
