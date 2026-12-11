# Beat Wizards project context

Inspected 2026-12-11. Root: `C:/PersonalShit/BeatWizards/BeatWizards`.
Baseline commit `001dbf8` (`setup`), clean working tree, empty Assets, no scenes or gameplay scripts.
Unity **6000.3.13f1**, built-in renderer (no custom pipeline), original legacy input setting.
No Unity MCP is configured. Local editor and Windows/WebGL modules exist; Android/iOS modules do not.
Implementation uses ordinary MonoBehaviours, explicit scene references, Inspector ScriptableObjects,
Input System 1.19.0, uGUI/TMP 2.0.0 and Test Framework 1.6.0 (versions from this editor's bundled packages).
No URP conversion, networking, external assets or runtime dependencies are needed.
New content belongs to Assets/BeatWizards. Runtime and editor assemblies are separate.
The setup command only creates missing content; it never reseeds existing assets or scenes.
See README.md, BALANCING.md and IMPLEMENTATION_STATUS.md for the delivered state and evidence.
