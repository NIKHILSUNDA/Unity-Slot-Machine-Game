# Building without installing Unity locally (GitHub Actions + GameCI)

The workflow in `.github/workflows/webgl-build.yml` runs Unity in a container on GitHub's servers. It has **not been run yet**; expect to iterate once if GameCI's Unity image tag differs.

1. Push the repo to GitHub (public), branch `main`.
2. Actions tab -> **Acquire Unity activation file** -> Run workflow -> download the `.alf` artifact.
3. Open https://license.unity3d.com/manual, upload the `.alf`, choose a free **Personal** licence, download the `.ulf`.
4. Repo Settings -> Secrets and variables -> Actions -> add `UNITY_LICENSE` (full text of the `.ulf`), `UNITY_EMAIL`, `UNITY_PASSWORD` (your Unity account).
5. Actions -> **Build WebGL** -> Run workflow (or push to `main`).
6. The workflow generates the scene, runs the EditMode tests, builds WebGL and commits the scene, `.meta` files and `Build/WebGL/` back to `main` (commit message ends with `[skip ci]`). It also publishes the build to GitHub Pages (enable Pages from the `gh-pages` branch).
7. `git pull` to get the generated files. Check the Actions log for compile errors; fix and push again.
