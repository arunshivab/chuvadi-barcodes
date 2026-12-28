# Chuvadi.Barcodes — Documentation

This folder is the written record of the project, step by step, from idea to release.
Every document is numbered in the order it was written. Nothing here is deleted when it
goes out of date; it is superseded by a later document and the decision log says so.

## Setup

| # | Document | Purpose |
|---|----------|---------|
| 01 | [Create the repository](setup/01-create-repository.md) | Step-by-step instructions to create the GitHub repo, clone it, and land these docs as the first PR |

## Design

| # | Document | Status |
|---|----------|--------|
| 00 | [Project idea](design/00-project-idea.md) | Accepted |
| 01 | [Design proposal](design/01-design-proposal.md) | Draft — for review |
| 02 | [Milestone M1: scaffold and CI](design/02-m1-scaffold.md) | Merged |
| 03 | [0.1.0: QR Code family](design/03-0.1.0-qr-family.md) | Released in 0.1.0 |
| 04 | [0.1.0: imaging](design/04-0.1.0-imaging.md) | Released in 0.1.0 |
| 05 | [0.1.0 reader (with its 0.2.0 changes)](design/05-0.1.0-reader.md) | Released; updated in 0.2.0 |
| 06 | [0.1.0 benchmark](design/06-0.1.0-benchmark.md) | Released in 0.1.0 |
| 07 | [0.2.0: Data Matrix encoder](design/07-0.2.0-datamatrix.md) | Released in 0.2.0 |
| 08 | [0.2.0 benchmark](design/08-0.2.0-benchmark.md) | Released in 0.2.0 |
| — | [Decision log](design/DECISIONS.md) | Living document |
| — | [Sources](design/SOURCES.md) and the [clean-room trace](design/cleanroom/TRACE.md) | Living documents |

Later design notes are added as `09-…` and so on.

## API reference

Generated from XML doc comments: [api/README.md](api/README.md). Regenerate with
`python3 tools/gen_api_docs.py`.
