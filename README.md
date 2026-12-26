# Relance

[![relance](https://img.shields.io/badge/relance-0f766e)](https://github.com/topics/relance)
[![data-visualization](https://img.shields.io/badge/data--visualization-0f766e)](https://github.com/topics/data-visualization)
[![canvas](https://img.shields.io/badge/canvas-0f766e)](https://github.com/topics/canvas)
[![vanilla-js](https://img.shields.io/badge/vanilla--js-0f766e)](https://github.com/topics/vanilla-js)
[![single-file](https://img.shields.io/badge/single--file-0f766e)](https://github.com/topics/single-file)
[![isometric](https://img.shields.io/badge/isometric-0f766e)](https://github.com/topics/isometric)
[![solar-system](https://img.shields.io/badge/solar--system-0f766e)](https://github.com/topics/solar-system)
[![screensaver](https://img.shields.io/badge/screensaver-0f766e)](https://github.com/topics/screensaver)
[![project-management](https://img.shields.io/badge/project--management-0f766e)](https://github.com/topics/project-management)

Relance is a personal study of visual management: to see at a glance what is moving, what is stuck and who has it, without having to ask. The name is Portuguese for "a glance". Here, one communications department is seen in two ways, from the same data model.

| Folder | What it is |
| --- | --- |
| `campus/` | **A Glance at Earth**, the isometric campus: one island per area, with its task board and its board of what is already done, the people, and what one area sends to another. |
| `panorama/` | **A Glance from Orbit**, the 3D panorama: the same department as a solar system, with the team around a star, the areas as planets, the items as moons and threads linking the areas. |
| `data/` | `example.json`, the example data both pages show. |
| `adapt/` | To see your own work in the panorama: the guide you hand to an AI assistant and the checker for the data file. |
| `screensaver/` | The panorama as a Windows screensaver. |

Each page is a single HTML file, drawn on canvas, with no library. To see one, open the `index.html` of its folder in a browser.

Live: [A Glance at Earth](https://lamimwork.github.io/relance/campus/) and [A Glance from Orbit](https://lamimwork.github.io/relance/panorama/).

## One project, three pieces

Relance is this repository and [relance-desk](https://github.com/Lamimwork/relance-desk): one project with one goal. Each piece is a glance at the work from a different distance (Earth, Orbit and Desk, for short):

| Piece | Where | Its part |
| --- | --- | --- |
| A Glance at Earth | `campus/` | The team's room: you go in to see what each area has on its boards, who is where and what one area sends to another. |
| A Glance from Orbit | `panorama/` | The view from far away: everything at once. It also runs as a screensaver. |
| A Glance at my Desk | [its own repository](https://github.com/Lamimwork/relance-desk) | The panel on the desk: what needs you right now. |

## Use the panorama with your own data

The panorama opens with an example department. To see yours in its place, there are three steps:

1. **Tour the example.** Drag to turn, click a planet, scroll to dive in. The **P** key starts the tour: the scene moves on its own from system to system and shows the lists of each one.
2. **Build your file.** Hand [`adapt/guide.txt`](adapt/guide.txt) to your AI assistant, in the folder where your work files are (spreadsheets, task lists, notes, whatever there is). It asks what it needs to know, reads your areas, tasks and processes and writes `my-data.json`.
3. **Bring the file to the page.** Drag the `.json` onto the panorama, or use **More → Load my file**. The page checks the file and, if something is wrong, lists the problems for you to hand back to the assistant.

The file is kept only in your browser. The page sends nothing anywhere, and **More → Back to the example** deletes it.

With Node.js installed, you can check the file beforehand, with the same rules as the page:

```
node adapt/check.mjs my-data.json
```

If you copy this repository to keep your own work in it, keep `my-data.json` out of it: the `.gitignore` already ignores files with that name.

## In Portuguese

The pages are written in English and can also show in Portuguese: add `?lang=pt` to the address, or put `"lang": "pt"` in your data file. The names and texts in your data are shown as you wrote them either way.

## Screensaver

The tour also works as a Windows screensaver, with the example or with your data. The instructions are in [`screensaver/`](screensaver/README.md).

## Data

Everything here is made up: the organization is the "Example NGO", and the people, the tasks and the dates do not exist. Real data never goes into this repository.

There is a single model:

- `nodes`: areas (project or system), people and items. Each item belongs to an area (`g`) and has a state (`e`): `running`, `building`, `blocked`, `done` or `note`.
- `links`: `feeds` (one area sends something to another), `blocks` (one task holds another up) and `depends` (who has the task).
- `today`, `where` and `done`: where to start, where each person is and what has already been done in each area. Only the campus uses them.
- `core` and `dates`: the central point of the map and the coming dates. Only the panorama uses them.
- `lang`: `"pt"` shows the page in Portuguese; without it, English.

Each HTML file carries an embedded copy of `data/example.json`, so it opens on its own. The format, field by field, is in [`adapt/guide.txt`](adapt/guide.txt).

## License

MIT. The text is in `LICENSE`.
