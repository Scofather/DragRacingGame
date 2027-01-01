# Third-party assets

Every asset in `Assets/ThirdParty/` must have a licence that allows use in a game that is sold or
earns money from ads and purchases. Record each one here before committing it.

| Asset | Source (store page) | Licence | Bought / downloaded | Used for |
|-------|---------------------|---------|---------------------|----------|
| Rally hatchback (`Resources/Cars/street_coupe.fbx`) | Original model made for this game in Blender | Own work | 2026-12-31 | Street Coupe |

## Car models

The game loads car models from `Assets/ThirdParty/Resources/Cars/<car id>.prefab`. The car IDs are
`street_coupe`, `kestrel_r`, `ironclad_gt` and `halcyon_x` (see `Assets/Scripts/Career/CatalogDefault.cs`).
Rivals drive their tier's car. A prefab should face +Z (forward) with its origin on the ground
between the wheels; `CarVisual` scales it to 4.5 m long. With no prefab for a car, the game keeps the
built-in primitive shapes.

Pick models that don't copy a real manufacturer's design or badges: the cars' names are original
and the models should be too.
