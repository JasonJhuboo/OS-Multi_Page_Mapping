# OS-Multi_Page_Mapping

A local Blazor app for printing Ordnance Survey maps for a map case. You get exactly the area you need, on as few A4 pages as possible, at the original scale, with no loss of quality.

Load one or more map-sheet PDFs exported from OS Maps, in any order. The app reads the grid numbers printed around each sheet and joins the sheets into one seamless map. Drag a rectangle over the area you want. The app lays A4 pages over it (portrait or landscape) and you can drop any pages you don't need. Then print through the normal print dialog or download the PDF.

## Features
- **Automatic joining.** Sheets are placed on the OS National Grid using their printed grid labels. Sheets that overlap are cut at the middle of the overlap.
- **Supported scales:** 1:10,000, 1:12,500, 1:25,000, 1:40,000 and 1:50,000. All loaded sheets must be the same scale.
- **Lossless output.** Each original map page is copied into the output PDF unchanged and clipped to the window each print page needs. The map JPEG is never decoded or re-compressed. After every export the app checks that each image stream is byte-identical to the original (SHA-256) and refuses to export if not.
- **Same scale as the original.** 1 km on your printout is the same length as on the OS sheet.
- **Pages:** A4 only. Overlap between pages is 0–20 mm (default 10 mm). The printer margin is 0–20 mm (default 5 mm) and is remembered. Click a page tile on the map to drop it.
- **Clean pages.** Pages contain map only. The OS copyright line is printed once, at the bottom of the last page.

## Running
Requires the .NET 10 SDK.

```
dotnet run --project OsMapping --launch-profile http
```

Open http://localhost:5036.

- **Navigating the map:** left-drag pans and the mouse wheel zooms.
- **Choosing an area:** Shift+drag, or turn on **Select area**, to draw the area to print.
- **Printing:** in the print dialog set **Scale: 100% / Actual size**, not "Fit to page", or the scale will be slightly off.

## Tests
- Unit tests are fast and use FakeItEasy fakes, with no files or PDF libraries: `dotnet test OsMapping.UnitTests`
- Integration tests use the real PDF libraries and real OS sheets, and are run only when needed: `dotnet test OsMapping.IntegrationTests --filter Category=Integration`

The integration tests expect your own OS sheet PDFs in a `MAP` folder at the repository root. OS map data is licensed to the individual subscriber, so `MAP/` and all `*.pdf` files are git-ignored and must never be committed.

## Libraries
- [PdfPig](https://github.com/UglyToad/PdfPig) (Apache-2.0) reads the PDFs.
- [PDFsharp](https://github.com/empira/PDFsharp) 6.2.4 (MIT) writes them. Later versions are AGPL, so stay on 6.2.x.
