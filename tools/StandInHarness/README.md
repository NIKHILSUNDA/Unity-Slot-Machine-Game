# Stand-in harness (NOT Unity)

Compiles every script in `Assets/` with Roslyn against hand-written stand-ins for the Unity API, runs the unit tests,
runs the scene generator against an in-memory fake `AssetDatabase`/`SerializedObject` (verifying field names, asset paths and
non-null references) and drives the generated scene through gameplay scenarios with a simulated frame loop.

It cannot prove Unity compatibility (stand-ins may differ from the real API) and renders nothing.

Run from this folder (needs the .NET 8 SDK): `dotnet run -- all` (or `tests`, `scene`).
