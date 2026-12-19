# Building without installing Unity (GitHub Actions + GameCI)

`.github/workflows/webgl-build.yml` runs Unity inside a container on GitHub's servers. **It has not been run yet**, so the first run is also the first real Unity compile of this project; expect to read the log and possibly fix an error.

## One-time setup (a few clicks, nothing to install)
1. Push the repo to your public GitHub repository, branch `main`.
2. Actions tab -> **Acquire Unity activation file** -> Run workflow -> download the `.alf` artifact from the finished run.
3. Open https://license.unity3d.com/manual, upload the `.alf`, choose a free **Personal** licence, download the `.ulf`. (If Unity no longer offers manual Personal activation, use a Unity Pro/Plus serial as described at https://game.ci/docs/github/activation.)
4. Repo Settings -> Secrets and variables -> Actions -> new secrets: `UNITY_LICENSE` (the full text of the `.ulf`), `UNITY_EMAIL`, `UNITY_PASSWORD`.
5. Settings -> Pages -> source: branch `gh-pages` (appears after the first successful run).

## Running
Actions -> **Build WebGL** -> Run workflow (it also runs on every push to `main`). Steps:
1. EditMode tests (compiles every script in real Unity).
2. `GenerateProject` creates `Assets/Scenes/Main.unity`, the `SlotSymbol` prefab, `Assets/Settings/*` and **all `.meta` files**, and commits them to `main`.
3. WebGL build into `build/WebGL`; the job verifies `index.html`, `*.wasm`, `*.data`, `*.loader.js`, `*.framework.js` exist, uploads them as an artifact, commits them to `Build/WebGL/` and publishes them to GitHub Pages.
Commits made by the workflow end with `[skip ci]` so they do not trigger another run. Afterwards run `git pull`.

## If a step fails
- *Licence errors*: redo steps 2-4. - *Unity image not found*: change `unityVersion` in the workflow and `ProjectSettings/ProjectVersion.txt` to another 2022.3.x LTS. - *Compile errors*: the log shows file and line; send it over and fix it.
