# Gizmo XYZ

Game compatibility for 0.6.30: Cities: Skylines II 1.7.0f1.

**Supported languages (23) / 지원 언어**

Korean (한국어) · English (English) · Simplified Chinese (简体中文) · Japanese (日本語) · Spanish (Español)

French (Français) · Russian (Русский) · Italian (Italiano) · German (Deutsch) · Traditional Chinese (繁體中文)

Brazilian Portuguese (Português do Brasil) · Arabic (العربية الفصحى) · Egyptian Arabic (العربية المصرية) · Bengali (বাংলা) · Hausa (Hausa)

Hindi (हिन्दी) · Indonesian (Bahasa Indonesia) · Marathi (मराठी) · Nigerian Pidgin (Naijá) · Swahili (Kiswahili)

Telugu (తెలుగు) · Urdu (اردو) · Vietnamese (Tiếng Việt)

Move, rotate and duplicate buildings, props and trees with a 3D gizmo in Cities: Skylines II.

Choose a language in Gizmo XYZ settings, or follow your game language.

## Main features

- Gizmo axes start at the object’s center.
- The same shortcuts work in the editor.

- **Ctrl+T:** edit the selected object. The selection panel closes and Gizmo opens.
- **Ctrl+D:** duplicate the selected object.
- Switch from editing to copying in the toolbar. Choose a spacing and copy count to preview a row before placing it.
- Drag an axis to move. Drag the center for free movement.
- **R:** switch between move and rotate. Hold **Shift** to rotate in 15° steps.
- **T:** switch between local and global axes.
- **G:** align the pivot with terrain height.
- Pick a rotation pivot from the nine-point selector.
- **Enter:** confirm and continue. In duplicate mode, place another copy.
- **Esc:** cancel the pending preview. Confirmed objects remain.
- Optional Anarchy and Transform Lock buttons appear when Anarchy is available.

You can load your saved city after disabling or uninstalling Gizmo XYZ. Saved edits remain in place.

## Bugs and feedback

Use GitHub Issues or the Paradox Forum thread. Include reproduction steps, game/mod versions, a screenshot and the relevant log from:

`%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Logs\GizmoXYZ`

---

# Gizmo XYZ — 한국어

Gizmo XYZ 설정에서 게임 언어를 따르거나 원하는 언어를 직접 고를 수 있습니다.

시티즈: 스카이라인 II의 건물·프롭·나무를 기즈모로 이동·회전·복제합니다.

## 주요 기능

- 기즈모 축은 오브젝트의 중심에 표시됩니다.
- 에디터에서도 같은 단축키를 사용할 수 있습니다.

- **Ctrl+T:** 선택한 오브젝트를 편집합니다. 선택 창이 닫히고 Gizmo가 열립니다.
- **Ctrl+D:** 선택한 오브젝트를 복제합니다.
- 도구 모음에서 복제로 전환하고 간격과 개수를 정하면 한 줄로 배치할 위치를 미리 볼 수 있습니다.
- 축을 드래그해 이동합니다. 중심점을 드래그하면 자유롭게 움직입니다.
- **R:** 이동·회전을 전환합니다. 회전 중 **Shift**를 누르면 15°씩 움직입니다.
- **T:** 로컬·글로벌 축을 전환합니다.
- **G:** 기준점을 지면 높이에 맞춥니다.
- 9점 선택기로 회전 기준점을 바꿉니다.
- **Enter:** 확정 후 계속 편집합니다. 복제 모드에서는 다음 복사본을 배치합니다.
- **Esc:** 미확정 프리뷰를 취소합니다. 확정한 오브젝트는 유지됩니다.
- Anarchy가 있으면 Anarchy·Transform Lock 버튼을 사용할 수 있습니다.

Gizmo XYZ를 비활성화하거나 삭제해도 저장한 도시를 불러올 수 있습니다. 저장된 편집 결과는 그대로 유지됩니다.

## 오류·버그 제보

GitHub Issues 또는 Paradox Forum에 재현 방법, 게임·모드 버전, 스크린샷과 해당 실행의 로그를 첨부해 주세요.

`%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Logs\GizmoXYZ`



## Build

Install the official Cities: Skylines II Modding Toolchain, .NET 9 SDK and Node.js 18 or newer. The game SDK environment variables must be set. Game assemblies are not included.

```powershell
cd ui
npm ci
npm run build
cd ..
dotnet build src/GizmoXYZ.csproj -c Release
dotnet run --project tests/Tests.csproj -c Release
node tests/localization.cjs
node tests/gizmo-view.cjs
node tests/actions-insertion.cjs
```

Build output: `local/GizmoXYZ`. See [TRANSLATING.md](TRANSLATING.md) for translations and [NOTICE.md](NOTICE.md) for references and third-party notices.

Version 0.6.29 · [Changelog](CHANGELOG.md)
