# Om Touk — Traditional Cambodian Racing Boat (`OmTouk_PlayerBoat`)
# Om Touk — Traditional Cambodian Racing Boat (`OmTouk_PlayerBoat`)

Aligned to **Om_Touk — Shared Boat Technical Specification**.

## 1. Geometry, Pivot & Waterline (Verified)

| Property | Shared Spec | Verified Value |
|---|---|---|
| **FBX Asset** | — | `Assets/OmTouk/Models/Boat/OmTouk_RacingBoat.fbx` |
| **Unity Prefab** | — | `Assets/OmTouk/Prefabs/OmTouk_PlayerBoat.prefab` |
| **Material** | URP Lit | `Assets/OmTouk/Materials/OmTouk_Boat_Main.mat` (`Universal Render Pipeline/Lit`) |
| **Textures** | — | `OmTouk_Boat_Albedo.png` (`2048x2048` sRGB), `OmTouk_Boat_MetallicSmoothness.png` (`2048x2048` Linear) |
| **Length** | `3.0 m` | `3.006 m` (`Z ∈ [-1.501, +1.505]`) |
| **Width** | `0.7 m` | `0.700 m` (`X ∈ [-0.350, +0.350]`) |
| **Height** | `0.4 m` | `0.402 m` (`Y ∈ [-0.150, +0.253]`) |
| **Crew capacity** | `3` | `3` inline seats (`CrewSeat_01`..`03`) |
| **Unity scale & axes** | `1 unit = 1 m`, `+Z` fwd, `+Y` up, `+X` right | `1 unit = 1 m`, `+Z` fwd (Naga), `+Y` up, `+X` right |
| **Root pivot & waterline** | `(0, 0, 0)`, `Y = 0` | `(0, 0, 0)`, `Y = 0` matches `RiverEnvironment.waterLevel` |
| **Highest / Lowest hull point** | `+0.25` / `-0.15` | `+0.253 m` / `-0.150 m` |
| **Visual polygon budget** | Moderate low-poly | `2,232` triangles / `1,520` vertices |

## 2. Object Hierarchy & Crew Anchors

```text
OmTouk_PlayerBoat (Root — Rigidbody + 3 BoxColliders)
├── Boat_Hull          (Main wooden hull, gunwales, floor, 4 ribs, fore/aft decks)
├── Boat_NagaHead      (Front Naga dragon head, gold collars, fanned crown, fangs, eyes) [z = +1.12]
├── Boat_SternTail     (Upturned pointed Khmer stern horn, gold finial, ribbons) [z = -1.24]
├── CrewSeat_01        (Crew anchor 1, top surface, facing +Z) [0, 0.12, +0.75]
├── CrewSeat_02        (Crew anchor 2, top surface, facing +Z) [0, 0.12,  0.00]
├── CrewSeat_03        (Crew anchor 3, top surface, facing +Z) [0, 0.12, -0.75]
├── Paddle_01_Front    (Starboard paddle; pivot at top T-grip) [+0.21, 0.232, +0.79]
├── Paddle_02_Mid      (Port paddle; pivot at top T-grip)      [-0.21, 0.232, +0.04]
└── Paddle_03_Rear     (Starboard paddle; pivot at top T-grip) [+0.21, 0.232, -0.71]
```

- **Crew Anchors:** Parent the 3 crew member prefabs under `CrewSeat_01` (`(0, 0.12, +0.75)`), `CrewSeat_02` (`(0, 0.12, 0)`), and `CrewSeat_03` (`(0, 0.12, -0.75)`) at local `(0, 0, 0)` with `localRotation = identity` (`+Z` forward).
- **Paddle Animation:** Each `Paddle_*` object's local origin `(0, 0, 0)` is at its top T-grip; animate strokes by sweeping `localEulerAngles.x` around the grip pivot.

## 3. Collision & Rigidbody Setup (Configured on `OmTouk_PlayerBoat.prefab`)

All physics components live on the single **`OmTouk_PlayerBoat` root GameObject**:

- **3 `BoxCollider` Components (Compound Hull Envelope):**
  1. **Main Collider:** `Center = (0, 0.02, 0)`, `Size = (0.66, 0.30, 1.60)`
  2. **Bow Collider:** `Center = (0, 0.02, 1.05)`, `Size = (0.38, 0.30, 0.65)`
  3. **Stern Collider:** `Center = (0, 0.02, -1.05)`, `Size = (0.44, 0.30, 0.65)`
- **Single `Rigidbody` on Root:**
  - `Automatic Center of Mass`: `false` (`m_ImplicitCom: 0`)
  - `Center of Mass`: `(0, -0.10, 0)`
  - `Mass`: `120` kg, `Linear Damping`: `1.2`, `Angular Damping`: `3.5`
  - `Use Gravity`: `false`, `Interpolation`: `Interpolate`, `Collision Detection`: `Continuous`
  - `Constraints`: `FreezePositionY | FreezeRotationX | FreezeRotationZ`

Assign a low-friction `PhysicsMaterial` (`dynamicFriction = 0.05`, `staticFriction = 0.05`, `bounciness = 0.15`, `frictionCombine = Minimum`) if needed for smoother bank/boat glancing deflection.

## 4. Camera Rig Specification (For Chase Camera Controller)

When implementing `BoatFollowCamera.cs` to follow `OmTouk_PlayerBoat`:
- **Follow Offset (boat yaw space):** `(0, 3.2, -5.5)`
- **Look Target (boat yaw space):** `(0, 0.6, 0.7)`
- **Vertical FOV:** `65°`
- **Tracking:** Smooth position and rotation damping; follow boat yaw (`eulerAngles.y`) without inheriting visual boat roll (`eulerAngles.z`).
