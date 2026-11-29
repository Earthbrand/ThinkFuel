# Think Fuel: getting a build onto your iPhone (TestFlight)

Same route as Static Frontier: **GitHub** (private repo) → **Unity Build Automation** builds the iPhone app on Unity's Macs → a small **GitHub workflow** uploads it to **TestFlight**.

Already done: the App Store Connect record (Think Fuel, bundle ID `ca.orbitnorthsoftware.thinkfuel`), the server (C:\Server\games\thinkfuel) and its Cloudflare routes.

## 1. Apple: a provisioning profile for Think Fuel (once)
developer.apple.com > Certificates, Identifiers & Profiles > **Profiles** > **+**
- Distribution: **App Store Connect**
- App ID: Think Fuel (`ca.orbitnorthsoftware.thinkfuel`)
- Certificate: your existing **Apple Distribution** certificate (the one Static Frontier uses)
- Name: `Think Fuel App Store` > Generate > **Download** it into `C:\dev\signing`

## 2. GitHub: the private repository (once, then any time you want to send changes)
1. On github.com, create an **empty private** repository named `ThinkFuel` (no README, .gitignore or license).
2. Double-click `C:\dev\ThinkFuel\PUSH-TO-GITHUB.cmd`. It commits the project, double-checks the server key is left out, and pushes.
3. In the repo: Settings > Secrets and variables > Actions > add the same three secrets as Static Frontier:
   `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_P8` (the whole text of the AuthKey .p8 file).

## 3. Unity Build Automation (once)
In Unity Cloud > DevOps > Build Automation:
1. Add a project for Think Fuel and connect it to the GitHub repo `ThinkFuel` (branch `main`).
2. Add an **iOS** build target:
   - Unity version: **6000.6.7f1**; Xcode: latest
   - Bundle ID: `ca.orbitnorthsoftware.thinkfuel`
   - Signing credentials: your existing distribution certificate (.p12 + its password) and the new `Think Fuel App Store` profile
   - Advanced settings > **Pre-export method name**: `ThinkFuel.Editor.CloudBuild.PreExport`
   - **Environment variable** `NAKAMA_SERVER_KEY` = the `NAKAMA_SERVER_KEY` value from `C:\Server\games\thinkfuel\.env`
     (open it yourself; never paste it into a chat). Without it the build plays offline only.
3. Start a build.

## 4. Upload to TestFlight (each build)
1. Build History > ... > **Download .IPA file**.
2. GitHub repo > Releases > Draft a new release > tag `build-1` (then build-2, ...) > attach the .ipa > tick **pre-release** > Publish.
3. Actions > **Upload to TestFlight** > Run workflow > type the tag > Run.
4. 10 to 30 minutes later it shows in App Store Connect > TestFlight. Add yourself to an **Internal Testing** group, then install it with the **TestFlight** app on your iPhone.

## What's in this project
| Path | What it is |
| --- | --- |
| `Assets/Scripts/Core/` | The puzzles, Golf, Four Down and progress (plain C#, tested outside Unity) |
| `Assets/Scripts/Online/ServerLink.cs` | Sign-in and every call to the Think Fuel server |
| `Assets/Scripts/UI/` | Every screen, built from code at start-up (no hand-made scenes or prefabs) |
| `Assets/Editor/CloudBuild.cs` | Build Automation hook: build number + server key |
| `Assets/Editor/PostBuild.cs` | Tells Apple the app uses only standard encryption |
| `Assets/Editor/ProjectSetup.cs` | Makes the scene and the URP settings automatically |
| `Assets/Resources/` | Hero art, worn texture, fonts (SIL Open Font License, included). `server_key.txt` is written by LINK-GAME and never committed |
| `Packages/com.heroiclabs.nakama-unity` | Nakama client 3.23.0, copied from Static Frontier's project |
| `setup/upload-to-testflight.yml` | The upload workflow; PUSH-TO-GITHUB puts it in `.github/workflows` |
| `Reference/prototype.html` | The web prototype, for matching look and behaviour |

In the editor on the server PC, the game talks to the server directly (127.0.0.1:7360). Phone builds use https://thinkfuel-api.orbitnorthsoftware.ca.

## OrbitNorth studio intro

Plays first at launch (Assets/Scripts/Studio/OrbitNorthIntro.cs, clips in Assets/OrbitNorth/Resources/OrbitNorth/). Version in use: **2026-11-28**. Copied unchanged from C:\Server\studio\intro\ and checked against CHECKSUMS.md5. Never edit these files; when Mike says VERSION.txt has changed, copy the new files in. Builds stop if a clip is missing (Assets/Editor/IntroCheck.cs).
