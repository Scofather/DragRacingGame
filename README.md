# Quarter Mile Rivals

A head-to-head quarter-mile drag racing game built with Unity 6 (URP). Pick your launch RPM, react to
the lights, shift in the green and beat your rival to the line. Win races to upgrade your car and climb
through the career.

## Open the project

1. Install Unity `6000.6.2f1` (see `ProjectSettings/ProjectVersion.txt`).
2. Open this folder in Unity Hub.
3. Run **Tools > Build Complete Drag Racing Game** to generate the scene, then press Play.

## Tests

The career, tuning and save logic has tests that run without Unity (needs the .NET 8 SDK):

```
dotnet test Tests/CareerTests
```

## Release

- [Release setup](docs/release-setup.md): signing key, ads, purchases and build steps
- [Store listing](docs/store-listing.md)
- [Privacy policy](docs/privacy-policy.md)
