<p align="center">
  <img src="docs/images/logo.png" width="112" alt="NetworkDiagramStudio logo: a switch connected to three devices on a dark teal tile">
</p>

<h1 align="center">NetworkDiagramStudio</h1>

<p align="center"><b>Build editable network diagrams, switchport charts and technician reports from local site data.</b></p>

<p align="center">
  <a href="https://github.com/TechSavageWorks/NetworkDiagramStudio/releases"><img src="https://img.shields.io/github/v/release/TechSavageWorks/NetworkDiagramStudio?include_prereleases&label=preview&color=1765c5" alt="Latest preview"></a>
  <img src="https://img.shields.io/badge/Windows-x64-0b1f43" alt="Windows x64">
  <img src="https://img.shields.io/badge/also-offline%20browser%20edition-0b1f43" alt="Offline browser edition">
  <img src="https://img.shields.io/badge/exports-Visio%20%C2%B7%20PDF%20%C2%B7%20SVG-ff8b17" alt="Exports Visio, PDF and SVG">
  <img src="https://img.shields.io/badge/code-signed-08b9f2" alt="Code-signed">
</p>

<p align="center">
  <a href="#download">Download</a> · <a href="#getting-started">Get started</a> · <a href="#features">Features</a> · <a href="#screenshots">Screenshots</a> · <a href="#updates-and-settings">Updates</a> · <a href="#development">Development</a>
</p>

<p align="center">
  <img src="docs/images/hero.png" width="900" alt="Core topology of the fictional Harbor Workshop site in the browser editor">
</p>

## Features

Network engineers can use the Windows application or the offline browser edition to turn site records into an editable drawing set.

<table>
  <tr>
    <td width="33%" valign="top"><h3>📥 Import site data</h3>Configurations, SonicWall EXP settings, Auvik XLSX/CSV reports and show-command captures, each file and category selectable.</td>
    <td width="33%" valign="top"><h3>🗺️ Drawing set</h3>Core topology with WAN handoffs, a site map, wireless pages, port maps, port inventory, VLANs and routing.</td>
    <td width="33%" valign="top"><h3>🔌 Real faceplates</h3>A sourced hardware catalog with model-specific port banks, stacks and chassis modules, plus your own Visio stencils.</td>
  </tr>
  <tr>
    <td valign="top"><h3>✏️ Edit drawing</h3>Move, align, resize and rotate, edit cable bends and text in place, with snapping and full undo.</td>
    <td valign="top"><h3>📋 Switchport reports</h3>Wall charts, paper-sized sheets and inventory booklets with VLAN, LAG and voice markers.</td>
    <td valign="top"><h3>📤 Export</h3>Editable Visio, vector PDF, 300 dpi PNG, SVG and an offline interactive HTML viewer.</td>
  </tr>
</table>

### Import and inventory

- **Import site data:** supported configurations, Base64 SonicWall EXP settings, Auvik XLSX/CSV reports and show-command captures. Enable each file and choose identity, ports, links, VLANs, routes and bridges separately. Captures are parsed locally and commands are never executed.
- **Switchport workspaces and RouterOS:** open existing Switchport Diagram Builder workspaces and supported unencrypted RouterOS backups.
- **Device roles:** 21 roles, including servers, hypervisor hosts, virtual machines, HCI nodes, storage, phones, workstations, printers, cameras and controllers, and 43 recognized server/storage/platform families.
- **Hardware:** model-specific faceplates, declared stack members and chassis modules; confirm member and module models in **Device details**. Import supported Visio masters, front-view images or saved hardware packs.

### Drawing set

- **Core topology** with documented WAN handoffs, a **site map**, **wireless connections**, **switch port maps**, **port inventory**, **VLAN and routing** records and an optional trunk matrix.
- **Pages sidebar:** expandable page groups in their own sidebar; rename pages and choose which devices go on named pages.
- **Paper:** Letter, A4, A3 and other sizes, or **Dynamic / Fit all**, with Auto-fit, readable minimum text sizes, page locks and calibrated **Actual size** checking.
- **Organize connections:** compare compact layouts or even line spacing and apply the result as one undoable action.

### Edit, report and export

- **Edit drawing:** box-select, align, space, group, resize and rotate; edit cable bends, endpoints, cable type and speed; edit text directly on the diagram.
- **Styles:** project-wide **Text styles**, **Link styles** shared between cables and the connection key, and custom connection types.
- **Switchport reports:** wall charts, paper-sized sheets and complete inventory booklets, with one shared VLAN/LAG palette, title, logo, serial numbers, asset tags and notes.
- **Export:** editable Visio, vector PDF, 300 dpi PNG, SVG, **Interactive HTML** and per-device report packages.
- **Projects:** save and reopen the complete project, including report selections, colors, metadata, imported evidence and drawing edits.

The full feature reference, every walkthrough and the remaining screenshots are in the **[user guide](docs/USER_GUIDE.md)**.

## Screenshots

<table>
  <tr>
    <td width="50%" align="center"><b>VLAN-marked faceplates, trunks and a port inventory</b><br><img src="docs/images/port-map.png" alt="Current editor showing a fictional switch port map, VLAN and LAG markers, and consecutive port maps before inventories in the sidebar"></td>
    <td width="50%" align="center"><b>Connection type, speed, thickness, color and captions in one dialog</b><br><img src="docs/images/legend-connections.png" alt="Connection-key properties with integrated cable settings, live line preview and clear buttons"></td>
  </tr>
  <tr>
    <td align="center"><b>Review connection improvements before applying them</b><br><img src="docs/images/organize-connections.png" alt="Organization preview with current and proposed cable length, bends, crossings and drawing footprint"></td>
    <td align="center"><b>Readable wireless sheets on fixed paper</b><br><img src="docs/images/wireless-paper.png" alt="First of four actual generated readable Letter wireless sheets for a fictional eight-member stack with 32 uplinks"></td>
  </tr>
</table>

More screenshots are in the [user guide](docs/USER_GUIDE.md#more-screenshots).

## Download

NetworkDiagramStudio is in preview: every release so far is a preview, so there is no "latest stable" release yet.

<p>
  <a href="https://github.com/TechSavageWorks/NetworkDiagramStudio/releases"><b>⬇️ Get the latest preview</b></a> (releases page)
</p>

| File | What it is |
| --- | --- |
| `NetworkDiagramStudio.exe` | Portable Windows x64 desktop edition, code-signed. Place it in a writable folder and launch it there. |
| `NetworkDiagramStudio-web.zip` | Offline browser edition. Extract the ZIP and open `NetworkDiagramStudio.html` in a current desktop browser. |
| `SHA256SUMS.txt` | SHA-256 checksums for both files. |

A pull request or local build may contain changes awaiting release validation.

## Requirements

- The desktop edition targets Windows x64 with the Microsoft Edge WebView2 Runtime. The executable includes its .NET runtime.
- The browser edition needs a current browser with JavaScript modules, import maps and local file downloads. The bundled HTML opens directly from disk.
- Eligible legacy picture masters load locally. Other legacy binary artwork requires installed desktop Microsoft Visio on Windows. Supported XML and modern stencil/drawing/template formats import locally; macros are not executed. Raster artwork remains a replaceable image.

## Getting started

1. Launch `NetworkDiagramStudio.exe`, or open the extracted `NetworkDiagramStudio.html`.
2. Select **Open sample site** to explore the fictional Harbor Workshop network. Select a drawing page to inspect its contents.
3. Select **New project** for your site. Enter the site name, then select **Import files** or **Paste configuration / commands**. Supply Auvik interface reports or supported operational captures for observed neighbors and link speeds.
4. Open **Connections** and resolve warnings.
5. Select **Save project** to keep the working project, then **Export…** (or **Visio**) to create the drawing set.

## How to use

- **Toolbar:** **View** changes only the on-screen view; **Styles** changes lettering and connections; **Page** controls paper and drawing content; **Output** saves or prints the current page. **Edit drawing** is always one click away.
- **Paper:** the **Paper** and orientation boxes beside the page picker change the current page; **Page options** (Paper & print) sets custom sizes, locks, margins and more pages.
- **Devices and pages:** reorder devices with **Up / Down** or drag and drop; use **Device order / Core pages** and **Pages & layout** to choose what goes where.
- **Switchport reports:** open **Switchport reports** in the header, select devices and a format, then **Build reports**.
- **Export:** open **Export…** and choose the current page, page group or all pages, then the format.
- **Help:** **User guide** in the top toolbar gives searchable, offline step-by-step help.

| Keys | What they do |
| --- | --- |
| Ctrl+Z / Ctrl+Shift+Z | Undo / redo (outside typing fields) |
| Ctrl+A (Command+A on macOS) | In Edit drawing, select the diagram content |
| Shift+click / Ctrl+click | Add to / toggle the selection |
| Shift+drag | Lock a move, cable or bend drag to one direction |
| Arrow keys | Nudge the selection (Shift ×10, Ctrl ÷10) |
| Space+drag or middle button | Pan |
| Alt+drag | Select or move a native panel detail; bypass snapping during a drag |
| Delete | Remove the selected cable bend |
| Enter / Escape | Save / cancel inline text; Escape also cancels a transform |

<details>
<summary><b>Editing, reports, paper and readability in detail</b></summary>

The complete walkthroughs moved to the user guide:

- [How to use](docs/USER_GUIDE.md#how-to-use): toolbar groups, groups and transforms, page locks, device scope, supplemental data, hardware, local stencil search and deliverables.
- [Switchport reports](docs/USER_GUIDE.md#switchport-reports): device details, VLAN and LAG colors, supplementary observations, report paper and the export package.
- [Drawing and port alignment](docs/USER_GUIDE.md#drawing-and-port-alignment): editing, port mapping, port maps, organize connections, snapping, undo, cable bends, link styles and page options.
- [Check printed readability at actual size](docs/USER_GUIDE.md#check-printed-readability-at-actual-size): screen calibration.
- [Wireless paper layout](docs/USER_GUIDE.md#wireless-paper-layout): readable AP cards on fixed paper.
- Reference: [hardware and configuration support](docs/HARDWARE_SUPPORT.md), [server, storage and virtualization catalogue](docs/ENDPOINT_HARDWARE.md), [layout guide](docs/FLEXIBLE_LAYOUT.md), [Switchport integration](docs/SWITCHPORT_INTEGRATION.md), [MikroTik faceplates](docs/MIKROTIK_FACEPLATES.md) and [optical geometry](docs/OPTICAL_GEOMETRY.md).
</details>

## Updates and settings

The Windows edition checks its public GitHub feed at startup, every five minutes while online, and when the window regains focus after two minutes. The update bar stays hidden until a newer release is detected. Open **Help** in the app header for **Check updates**, **Update details** and **Notices**. **Download** retrieves and verifies an offered executable; **Install and restart** is a separate decision. Save your project before restarting. The browser edition updates by replacing its extracted HTML with a newer download.

| What | Where |
| --- | --- |
| WebView profile, release cache, staged update, rollback copy and window position (Windows) | `%LOCALAPPDATA%\NetworkDiagramStudio` |
| Projects and exports | The location you choose in the save dialog |
| Screen calibration for **Actual size** | Saved locally in the app, separately from drawings and exports |

Site inputs are parsed locally. Saved project files and drawings can contain hostnames, addressing and the artwork you imported. More in the [user guide](docs/USER_GUIDE.md#updates-and-settings).

## Troubleshooting

- **Missing ports or uncertain topology:** import the corresponding device configurations and interface reports, and correct conflicting neighbors or unknown port mappings under **Connections** or **Hardware**.
- **Text needs more room:** generated captions wrap instead of using ellipses; enlarge an edited text box when its contents cannot fit at a readable size.
- **Complex or legacy artwork:** use the included PowerShell converter (`scripts/convert-stencil.ps1`) with installed desktop Visio, then import the hardware pack under **Hardware** and map its ports.
- **No update offered for a manually supplied build:** a build is offered only after it is published in the release feed; compare versions in **Update details** and retry with **Check updates**.
- **Desktop runtime unavailable:** install the Microsoft Edge WebView2 Runtime through your normal Windows software process, or use the browser edition.

More cases are in the [user guide](docs/USER_GUIDE.md#troubleshooting).

## Development

Read [AGENTS.md](AGENTS.md) and [DEVELOPMENT_HANDOFF.md](DEVELOPMENT_HANDOFF.md) first; the shared organization standard is in [docs/REPOSITORY_STANDARDS.md](docs/REPOSITORY_STANDARDS.md). Run these from the repository root with Node.js 22 or newer; the standalone browser build needs no package installation.

```sh
node scripts/check-repo.mjs
node --test
node scripts/build-web.mjs
```

Open `dist/NetworkDiagramStudio.html` after the build. To build the Windows executable, run this in PowerShell with the .NET 8 SDK installed:

```powershell
./scripts/build-windows.ps1
python scripts/package-release.py
```

[Release notes](docs/releases/) · [Code signing](docs/CODE_SIGNING.md) · [Third-party notices](docs/THIRD_PARTY_NOTICES.md)
