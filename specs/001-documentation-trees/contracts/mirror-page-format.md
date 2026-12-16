# Contract: generated HTML page

- Path: `<docs>/html/<tree>/<relative path>.html`, UTF-8, LF line endings, no BOM.
- Head contains `<meta name="marstown-source-sha256" content="HEX">` where HEX is the lowercase SHA-256 of the Markdown file text with CRLF and CR changed to LF.
- Head contains the title (first level-1 heading, else the file name) and one inline `<style>` block; no external files.
- Body is the converted Markdown. Text is HTML-escaped. Relative links ending `.md` become `.html`, anchors kept; other links are unchanged.
- An empty Markdown file gives a valid page with an empty body.
- Output depends only on the Markdown text and the page path, so a second run gives identical bytes.
- Ownership: pages are generated. `check` compares the hash marker only. `generate` rewrites any page whose bytes differ from the fresh output, so a hand edit is overwritten on the next run.
