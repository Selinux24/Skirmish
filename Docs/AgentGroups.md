# Agent Groups in Engine.PathFinding

This document describes the **agent groups** section inside `Engine.PathFinding`: how it is designed, how it works internally and how it is used in practice.

## Introduction (user manual)

A **group** is a set of agents that move as one: you point them at a destination and the system takes care of getting them all there. The API lives in `Engine.PathFinding` and does not depend on the concrete navigation algorithm: each pathfinding library registers a **backend** (like a content importer), and your code only ever touches `Engine.PathFinding` types — Recast or AStar classes never appear in it.

The basic flow, in six steps:

1. **Register the backend** once at startup (`GamePathFinderManager.RegisterPathFinder<RecastNavigationPathFinder>()`). The first registered becomes the active one (`GamePathFinderManager.Current`); `GamePathFinderManager.Use(name)` switches between registered backends.
2. **Define who your agents are**: an *agent type* — the concrete `AgentType` (name, height, radius, climb, slope, terrain filter) — registered in the navigation graph.
3. **Create a group** through the backend (`GamePathFinderManager.Current.CreateGroupCustom(graph, agentType, maxAgents)`) and register it in a `GroupManager`.
4. **Add agents** with `TryAddAgent(position)`: each one receives an identifier (`agentId`) you will use to refer to it later.
5. **Call `manager.Update(gameTime)` every frame**. That is all the manager needs per frame; without that call, nothing moves and nothing is computed.
6. **Request movement**: `group.RequestMove(destination)` sends the whole group to the same point; `group.RequestMove(agentId, destination)` moves only one agent.

The only important decision when using the API is **who moves the agents**, and the backend offers two group styles:

- **Managed group — "the system moves them"** (`CreateGroupManaged(...)`, an `IGroupManaged`; Recast's `Crowd`): the group simulates the full movement for you (direction, acceleration, dodging between agents, separation…). You give the destination and query where they are. Use it when you want the engine to carry the movement without you managing it.
- **Custom group — "you move them"** (`CreateGroupCustom(...)`, an `IGroupCustom`; Recast's `PathGroup`): the group only computes the routes (a single request for the whole group) and hands them to you; you decide how each agent moves (e.g. with your own controller). Use it when movement must obey external rules (a tank that pivots in place, units with their own physics…).

The rest of the API is common to both: read positions (`GetPositions`, `TryGetPosition`), the current target (`TryGetTarget`) and remove agents (`RemoveAgent`). Runtime configuration (`UpdateSettings`) is only available to consumers that work directly with a library's typed settings.

Quick tips:

- Agent identifiers are **stable**: you receive them when adding an agent and they never change.
- Operations that can fail return `bool` (`TryAddAgent`, `TryGetPosition`…): check the result instead of expecting sentinel values.

## 1. Overview

A *group* is a set of agents that share a movement target and a configuration profile, and that are updated as a block every frame. The `Engine.PathFinding` layer defines the backend-agnostic contracts (`IGroup`, `IGroupManaged`, `IGroupCustom`, `GroupManager`, `AgentType`, `IPathFinder`) independently of the navigation algorithm; each library provides a **backend** (registered with `GamePathFinderManager`) that creates settings, geometry input and groups. `Engine.PathFinding.RecastNavigation` has two group implementations:

- **`Crowd`**: port of the Detour/Recast *crowds* system. Simulates the full movement (steering, avoidance, separation, collisions).
- **`PathGroup`**: pathfinding only. Computes the routes of all agents in a single request and exposes them to **external controllers** (e.g. `TankManipulatorController` from the sample), which own the movement.

```
Engine.PathFinding                     (backend-agnostic contracts)
├── AgentType.cs                       concrete agent type (name, height, radius, climb, slope, filter)
├── IGroup.cs                          group contract: IGroup (agnostic) + IGroup<TAgentSettings> (typed settings)
├── IGroupManaged.cs                   managed groups: engine-driven simulation (Crowd)
├── IGroupCustom.cs                    custom groups: IsMoving, Arrived/Stopped, areas, routes
├── GroupManager.cs                    non-generic GroupManager (List<IGroup>) + generic GroupManager<TAgentSettings>
├── IPathFinder.cs                     factory (settings, geometry input, crowd/group)
├── GamePathFinderManager.cs           pathfinder registry: RegisterPathFinder/Current/Use/Names
├── PathFinderSettings.cs              settings + parameter bag (Set/Get/Has/Remove/ApplyParameters)
├── GroupSettings.cs                   creation settings (agent type + max agents)
└── IAgent.cs                          scene object bound to an agent type

Engine.PathFinding.RecastNavigation    (Recast backend: navmesh + crowds)
├── RecastNavigationPathFinder.cs      IPathFinder "Recast" (SupportsGroups = true)
├── GraphAgentType.cs                  internal agent type (FromAgentType conversion)
├── Detour/Crowds/Crowd.cs             IGroup<CrowdAgentSettings> + IGroupManaged, local simulation (steering, collisions…)
└── Detour/Crowds/PathGroup.cs         IGroup<CrowdAgentSettings> + IGroupCustom, routes only (no simulation)

Engine.PathFinding.AStar               (AStar backend: grid)
└── AStarPathFinder.cs                 IPathFinder "AStar" (groups: NotSupportedException)
```

## 2. Components

### 2.1 `IGroupAgentSettings`

Simulation profile applied to each agent of the group (local motion engine, not routes):

| Member | Description |
|---|---|
| `MaxAcceleration` | Maximum allowed acceleration |
| `MaxSpeed` | Maximum allowed speed |
| `ObstacleAvoidance` | Enables obstacle avoidance |
| `AvoidanceQuality` | Avoidance quality |
| `Separation` | Enables separation between agents |
| `SeparationWeight` | Separation weight |

### 2.2 `IGroup`, `IGroupManaged` and `IGroupCustom`

`IGroup` is the backend-agnostic group contract — no library-specific type escapes to callers:

- **Agent management**: `bool TryAddAgent(Vector3 pos, out int agentId)` (returns `false` if the group is full), `bool RemoveAgent(int agentId)` (`true` if it existed), `bool ContainsAgent(int agentId)`, property `int Count`.
- **Target and positions**: `bool TryGetTarget(out Vector3 target)` (`false` if no movement was ever requested), `(int Id, Vector3 Position)[] GetPositions()`, `bool TryGetPosition(int agentId, out Vector3 position)`.
- **Graph filters**: `IGraphQueryFilter GetFilter(int i)` / `SetFilter(int i, IGraphQueryFilter filter)` (filter index).
- **Movement**: `RequestMove(Vector3 pos)` (whole group towards a target) and `RequestMove(int agentId, Vector3 pos)` (single agent).
- **Simulation**: `Update(IGameTime gameTime)` — integrates the movement of all agents in the group.

`IGroup<TAgentSettings> : IGroup` only adds the typed configuration: `UpdateSettings(TAgentSettings settings)` (whole group) and `UpdateSettings(int agentId, TAgentSettings settings)` (one agent) — for consumers that work directly with a library (e.g. `SceneNavMeshTest` tunes `CrowdAgentSettings`).

`IGroupManaged : IGroup` marks a group whose movement the engine simulates internally (local steering, avoidance and separation); it adds no members beyond the base. Recast's `Crowd` implements it.

`IGroupCustom : IGroup` is the custom-movement group contract: `IsMoving`, the cycle-completion events `Arrived`/`Stopped`, the optional per-agent areas (`SetAreas`/`TryGetAreas`), the reports `NotifyPosition`/`NotifyArrived` and the route accessors `TryGetRoutePath(agentId, out IControllerPath route, out int version)` and `TryGetRoute(agentId, out Vector3 start, out IReadOnlyList<Vector3> corners, out Vector3 target)` (routes as plain points; `IsInArriveArea`/`IsInSlowDownArea` remain Recast-specific helpers on `PathGroup`). Backends that support groups implement it (Recast's `PathGroup`); others throw `NotSupportedException` from the backend factory.

`IGameTime` is the engine interface (`Engine.IGameTime`) with `ElapsedTime`/`TotalTime`/`ElapsedSeconds` etc.; the group always receives the game's `GameTime` for its simulation step.

### 2.3 `GroupSettings<T>`

Group creation data, where `T : AgentType`:

- `Agent`: agent type that will populate the group (readonly after construction).
- `MaxAgents`: maximum number of agents the group can manage (mutable).

### 2.4 `GroupManager` and `GroupManager<TAgentSettings>`

Two registries with the same behavior:

- `GroupManager` (non-generic): `Add(IGroup group)` / `Remove(IGroup group)` over any backend-agnostic group — the one to use when consuming through `Engine.PathFinding` only.
- `GroupManager<TAgentSettings>` (`where TAgentSettings : IGroupAgentSettings`): `Add<TGroup>(TGroup group)` / `Remove<TGroup>(TGroup group)` over groups that expose typed settings (`IGroup<TAgentSettings>`), e.g. `GroupManager<CrowdAgentSettings>` for runtime tuning.

`Update(IGameTime gameTime)` calls `Update` of each registered group. It is the only per-frame entry point.

### 2.5 Related types

- `AgentType` (concrete): name, height, `Radius`, `MaxClimb`, `MaxSlope` and `PathFilter` (`IGraphQueryFilter`). It is registered in the graph when built via `PathFinderDescription(settings, input, AgentType[] agents)`. In RecastNavigation the backend converts it to its internal `GraphAgentType` via `GraphAgentType.FromAgentType` (the same instance when it already is one).
- `IAgent<out T>`: property `AgentType`, for scene objects associated with an agent type (e.g. `GameAgent<TAgent, TController>` from the Crowds sample).
- `IGraphQueryFilter` / `GraphQueryFilter` / `BasicQueryFilter`: area/flag/cost filters agents use when searching positions and routes.

### 2.6 `PathGroup` (`Engine.PathFinding.RecastNavigation/Detour/Crowds/PathGroup.cs`)

**Pathfinding-only** implementation of `IGroup<CrowdAgentSettings>` and `IGroupCustom` (the backend-agnostic custom-movement contract); it is the group returned by `RecastNavigationPathFinder.CreateGroupCustom`. A single movement request computes the routes of all members and exposes them to external controllers. It does not simulate movement: no avoidance, separation, steering or integration — whoever consumes the routes owns the movement.

- Constructor `(Graph, CrowdParameters)`; `TryAddAgent(pos, out id)` projects the position onto the navmesh and initializes the corridor (`Arrived = true` until the first `RequestMove`).
- `RequestMove(pos)` preserves the formation: each agent keeps its displacement relative to the centroid around the requested point (`target_i = point + (pos_i - centroid)`). Requests are dispatched to the `PathQueue` in `Update` and results are copied into the corridors (`SetCorridor` + `FindCorners`), incrementing the route version.
- `NotifyArrived(agentId, pos)`: the controller reports its arrival; it updates position and corridor so the next request starts from the real position.
- `SetAreas(agentId, arriveRadius, slowDownRadius)` / `TryGetAreas(...)`: **optional** per-agent arrive and slow-down areas — XZ radii centered on the route target; radius ≤ 0 disables the area (both are disabled by default).
- `NotifyPosition(agentId, pos)`: the consumer reports the agent's live position so area queries and the formation use the current position instead of the route origin.
- `IsInArriveArea(agentId)` / `IsInSlowDownArea(agentId)`: `true` if the agent has an active route and its XZ distance to the route target is within the configured radius.
- `TryGetRoutePath(agentId, out IControllerPath route, out int version)`: the route as a `SegmentPath` polyline (current position → corners → target) plus its version; returns `false` if the agent already arrived. The consumer re-follows the route when the version changes.
- `TryGetRoute(agentId, out Vector3 start, out IReadOnlyList<Vector3> corners, out Vector3 target)`: the full route for drawing (fixed start point — where the agent was when the route was requested —, corners and target); the start does not follow the agent's live position. (A `StraightPath` overload also exists for internal use.)
- `IsMoving`: `true` while any agent has a requested target and has not arrived.
- Cycle-completion events (re-armed with each `RequestMove`):
  - `Arrived`: all agents requested in the cycle are inside their configured arrive area — requires **all** of them to have an area defined; if any lacks one, or any is still waiting for its first route, it does not fire.
  - `Stopped`: the move cycle completes — every requested agent has arrived (`NotifyArrived`) and all agents are at rest (stable position between updates). Stillness alone does not complete the cycle: an agent braking to turn in place or waiting for its route is not done.

### 2.7 Pathfinder registration (`GamePathFinderManager`, `IPathFinder`)

Pathfinders are registered once at startup, mirroring the content loader pattern (`FmtCollada`/`FmtObj`):

- `GamePathFinderManager.RegisterPathFinder<T>()` (`T : class, IPathFinder, new()`): registers the pathfinder by `Name`; the first registered becomes `Current`. Returns `false` on empty or duplicated names.
- `GamePathFinderManager.Current`: the active pathfinder (get/set). `GamePathFinderManager.Use(name)` selects a registered pathfinder by name; `GamePathFinderManager.Names` lists the registered names.
- `IPathFinder` factory members: `Name`, `SupportsGroups` (default `false`), `CreateSettings()`, `CreateGeometryInput(Func<Triangle[]>)`, `CreateGroupManaged(IGraph, AgentType, int maxAgents)` and `CreateGroupCustom(IGraph, AgentType, int maxAgents)` — the latter two throw `NotSupportedException` when the backend does not support groups.

Current backends: `RecastNavigationPathFinder` ("Recast", `SupportsGroups = true`) and `AStarPathFinder` ("AStar", groups not supported).

### 2.8 Settings parameter bag (`PathFinderSettings.Set`)

`Engine.PathFinding` only **transports** settings: library-specific options never become members of the shared settings class. The backend settings carry a private parameter bag:

- `Set(name, value)` stores a named option (throws on null/whitespace names), `Get<T>(name)` reads it back, `Has`/`Remove` query and delete.
- `ApplyParameters()` (called internally by the backend builders) copies the bag onto the backend settings by reflection: public settable properties matched by name, enums via `Enum.Parse` (ignore case) and numerics via `Convert.ChangeType`; an unknown key throws `ArgumentException`.

This keeps graph-file hashes stable (the bag is not serialized) while letting scenes tune each library with its own option names (e.g. `CellSize`, `BuildMode` for Recast).

## 3. How it works

### 3.1 Lifecycle

1. **Register the backend** once at startup: `GamePathFinderManager.RegisterPathFinder<RecastNavigationPathFinder>()` (optionally `RegisterPathFinder<AStarPathFinder>()`); select the active one with `GamePathFinderManager.Current` / `Use(name)`.
2. **Define the agent type** (concrete `AgentType` with `Radius`, `MaxClimb`, `MaxSlope`) and register it in the path finder description so the graph generates its query: `new PathFinderDescription(settings, input, [agentType])`. The backend converts it to its internal type when building (`GraphAgentType.FromAgentType` for Recast).
3. **Create the settings and geometry input** through the backend: `GamePathFinderManager.Current.CreateSettings()` (tune library options with `Set(name, value)`) and `GamePathFinderManager.Current.CreateGeometryInput(trianglesFunc)`.
4. **Create the group** through the backend — `CreateGroupCustom(graph, agentType, maxAgents)` for custom/route movement (`IGroupCustom`) or `CreateGroupManaged(...)` for engine simulation (`IGroupManaged`) — and register it in a `GroupManager`.
5. **Update every frame**: `manager.Update(Game.GameTime)`; the manager propagates `Update` to all groups.
6. **Read/write state**: `GetPositions()`, `TryGetPosition(...)`, `TryGetTarget(...)`, `IsMoving`, `RequestMove(...)`, route accessors (`TryGetRoutePath`/`TryGetRoute`) and, for typed consumers, `UpdateSettings(...)`.

### 3.2 Movement

- `RequestMove(pos)` finds the navmesh polygon closest to the target, stores the group target (`target`) and enqueues the request for **all** agents (`CrowdAgent.RequestMoveTarget(poly, pos)`).
- `RequestMove(agentId, pos)` enqueues the request only for that agent, using the filter at the agent's `QueryFilterTypeIndex`.
- `TryGetTarget(out target)` returns the last shared target; it returns `false` (with `default`) if no movement was ever requested.
- `PathGroup` shares this semantics (formation preserved + `PathQueue`), but does not move agents: routes are served via `TryGetRoutePath`/`TryGetRoute` and arrival is reported with `NotifyArrived`.

### 3.3 Filters by index

`Crowd` keeps a list of up to 16 filters (`DT_CROWD_MAX_QUERY_FILTER_TYPE = 16`). On creation, all slots are initialized with the agent type's `PathFilter`. `SetFilter(i, filter)` lets you change a specific filter at runtime and `CrowdAgentSettings.QueryFilterTypeIndex` selects which filter each agent uses (e.g. agents that cannot step on certain areas).

### 3.4 `Crowd.Update` pipeline (real implementation)

Each frame, `Crowd.Update(IGameTime)` runs in this order (port of Detour's `dtCrowd`):

1. `CheckPathValidity` — revalidates position/target against the navmesh and replans if needed.
2. `UpdateMoveRequest` — dispatches pending route requests to the queue (`movQueue`).
3. `ProcessPathResults` — copies route results into the agents' corridors.
4. `UpdateTopologyOptimization` — simplifies the route according to `OptimizeTopology`/`OptimizeVisibility`.
5. `GridRegisterAgents` — registers agents in the `ProximityGrid`.
6. `FindColliders` — finds nearby navmesh segments and agents (`CollisionQueryRange`).
7. `FindNextCorner` — computes the next corridor corner.
8. `TriggerOffMeshConnections` — activates off-mesh connections (jumps, etc.).
9. `CalculateSteering` — computes the desired velocity towards the next corner (respects `ObstacleAvoidance`). The desired velocity is scaled by `min(distance to target, slow-down radius) / slow-down radius` (original Detour formula), so the agent slows down proportionally near the goal and stops at it when `SlowDownRadiusFactor > 0`.
10. `VelocityPlanning` — adaptive velocity planning (`SampleVelocityAdaptative`).
11. `IntegrateAgents` — integration with `MaxAcceleration`/`MaxSpeed` (`dt` from `IGameTime`).
12. `HandleCollisions` — iterative overlap resolution (`CollisionResolveIterations` × `CollisionResolveFactor`, `Separation`/`SeparationWeight`).
13. `MoveAgents` — moves the agents over the navmesh.
14. `AnimateAgentsOverOffMeshConnection` — animates off-mesh traversals.

`TryAddAgent(pos, out agentId)` projects the position onto the nearest navmesh, creates a `CrowdAgent` in state `WALKING` and returns `true` with an incremental id; it returns `false` if the group already reached `MaxAgents`. `RemoveAgent(agentId)` removes it from the list and returns `true` if it existed.

### 3.5 `CrowdAgentSettings.FromAgent(GraphAgentType)`

Default settings factory from the agent type: agent height/radius, `MaxAcceleration = 1`, `MaxSpeed = 1`, `CollisionQueryRange = Radius * 12` (neighbor range for RVO avoidance), `PathOptimizationRange = Radius * 30`, `QueryFilterTypeIndex = 0`, avoidance and separation enabled (`SeparationWeight = 3`), `AnticipateTurns = true` and `SlowDownRadiusFactor = 0` (no slow-down). **Separation** applies between neighbors within `CollisionQueryRange` (same range as original Detour); mid-range repulsion is covered by RVO avoidance.

### 3.6 Group movement behavior

**Movement request (`RequestMove(pos)`):**

1. The clicked point is projected onto the navmesh (`FindNearestPoly` with filter 0): if it falls outside the walkable surface, everyone goes to the nearest walkable point, not the raw point.
2. It is stored as the group target (`target`, read with `TryGetTarget(...)`).
3. The N agents receive **the same target**: each moves to `DT_CROWDAGENT_TARGET_REQUESTING` and its route request is enqueued (same as original Detour: no formation preservation).

**Asynchronous route dispatch:** `UpdateMoveRequest` → `FireNewRequests` moves agents in `WAITING_FOR_QUEUE` to the `movQueue`, requests the route in the shared `PathQueue` (budget of `MAX_ITERS_PER_UPDATE = 100` iterations per frame) and moves them to `WAITING_FOR_PATH`; `ProcessPathResults` assigns the corridor and moves them to `TARGET_VALID`. States: `NONE → REQUESTING → WAITING_FOR_QUEUE → WAITING_FOR_PATH → VALID` (or `FAILED`).

**Local per-agent simulation:** each agent follows its own path (corridor corners), with obstacle avoidance (RVO, neighbors up to `CollisionQueryRange`), separation (neighbors up to `CollisionQueryRange`, weight `SeparationWeight = 3` by default) and collision resolution (`CollisionResolveIterations = 4` × `CollisionResolveFactor = 0.7`). With several agents at the same point, separation spreads them around the target. Slow-down near the goal only exists if `SlowDownRadiusFactor > 0` (by default `FromAgent` uses 0; the sample's `GroupEditor` allows tuning it): the desired velocity scales with `min(distance to goal, slow-down radius) / slow-down radius` (original Detour formula; stops at the goal).

**Arrival and end of movement:**

- When the corridor is exhausted, the steering direction is zeroed, `DVel`/`Vel` tend to 0 and the agent stops; `TargetState` stays at `TARGET_VALID`.
- `CheckPathValidity` keeps checking position and target every frame (retries with `TARGET_REPLAN_DELAY = 1` s); if the target becomes invalid (e.g. the navmesh changes), it replans. If the route fails, `TARGET_FAILED` and retry.
- `Crowd` does not expose a group end-of-movement signal (same as original Detour): the consumer inspects agent state (`TargetState`, positions) to know whether the group finished. Whoever needs that signal uses `PathGroup`, which exposes `IsMoving` and the `Arrived`/`Stopped` events.
- A new `RequestMove` during movement overrides the target: all agents re-anchor to the new point.

## 4. How to use it

### 4.1 Minimal example (backend-agnostic pattern)

```csharp
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation; // only for the backend registration

// 0. Startup (once): register backends like content importers.
//    The first registered becomes Current; Use(name) switches.
GamePathFinderManager.RegisterPathFinder<RecastNavigationPathFinder>();

// 1. Agent type (concrete, backend-agnostic; must be registered in the graph when built)
var agentType = new AgentType
{
	Name = "Tank",
	Height = 1.8f,
	Radius = 1.2f,
	MaxClimb = 0.9f,
	MaxSlope = 45.0f,
};

// 2. Settings + geometry input through the backend; library options via the parameter bag
var nmSettings = GamePathFinderManager.Current.CreateSettings();
nmSettings.Set("CellSize", 0.5f);
var input = GamePathFinderManager.Current.CreateGeometryInput(GetTrianglesForNavigationGraph);
// new PathFinderDescription(nmSettings, input, [agentType]).Build() -> graph

// 3. Group + manager (custom group: IGroupCustom)
IGroupCustom group = GamePathFinderManager.Current.CreateGroupCustom(graph, agentType, maxAgents: 10);
var groupManager = new GroupManager();
groupManager.Add(group);

// 4. Add agents (id to reference them later)
group.TryAddAgent(spawnPosition, out int tankId);

// 5. Per-frame update
groupManager.Update(Game.GameTime);

// 6. Movement
group.RequestMove(targetPosition);          // whole group
group.RequestMove(tankId, flankPosition);   // a specific agent

// 7. State
if (group.TryGetTarget(out Vector3 groupTarget)) { ... }
(int Id, Vector3 Position)[] positions = group.GetPositions();
if (group.TryGetPosition(tankId, out Vector3 tankPos)) { ... }

// 8. Routes for an external controller
if (group.TryGetRoutePath(tankId, out IControllerPath route, out int version)) { ... }
group.NotifyArrived(tankId, reachedPosition);

// 9. Removal
group.RemoveAgent(tankId);                  // true if the agent existed
```

Use `CreateGroupManaged(graph, agentType, maxAgents)` instead of `CreateGroupCustom` when you want the **system to move the agents** (local simulation with avoidance/separation): it returns an `IGroupManaged` — and `IGroup<CrowdAgentSettings>` when working directly with Recast, which adds `UpdateSettings`. Backend-agnostic consumers never touch library types: everything flows through `IGroup`/`IGroupManaged`/`IGroupCustom`, `AgentType` and the parameter bag. See §4.2 (sample `SceneGroups`) for the custom-group usage.

### 4.2 Sample `GroupsScene` (`Samples/03 TerrainSamples/SceneGroups`)

The scene consumes **only** `Engine.PathFinding`: the group is an `IGroupCustom` created through `GamePathFinderManager.Current.CreateGroupCustom(...)` — a single request computes the routes of all tanks — and each tank's movement is carried by its external `TankManipulatorController`. `Crowd` is not used here (it remains available for scenes that want local simulation with avoidance/separation). The backend is registered in `Program.cs` (`GamePathFinderManager.RegisterPathFinder<RecastNavigationPathFinder>()`).

- Builds the graph through the backend: `GamePathFinderManager.Current.CreateSettings()` with `Set("CellSize", 0.5f)`, `Set("CellHeight", 1f)`, `Set("PartitionType", "Layers")`, `Set("EdgeMaxError", 1.0f)`, `Set("BuildMode", "Tiled")`, `Set("TileSize", 16f)`, plus `CreateGeometryInput(GetTrianglesForNavigationGraph)` and `PathFinderDescription(nmSettings, input, [tankAgentType])`.
- Creates `tankAgentType` (concrete `AgentType`) from the tank's bounding box and a `GroupQueryFilter`.
- Each `GameAgent<AgentType, TankManipulatorController>` stores its agent id assigned by `pathGroup.TryAddAgent(pos, out agentId)` (seeded from the ground position picked in `StartItems`); the same loop configures its optional areas with `pathGroup.SetAreas(agentId, Radius × ArriveRadiusFactor, Radius × SlowDownRadiusFactor)`.
- In `Update`: `groupManager.Update(Game.GameTime)` computes the routes; the scene hands out routes with `pathGroup.TryGetRoutePath(id, out route, out version)` — if the version changed, `agent.Follow(route)` — syncs the live position with `pathGroup.NotifyPosition(id, pos)` (for area queries and the formation) and `pathGroup.IsMoving` gives group feedback; the events `pathGroup.Arrived`/`pathGroup.Stopped` (subscribed when the graph loads) report that all tanks are inside their arrive areas and that all have stopped; the arrival event also hides the per-tank debug routes until the next move request. `TankManipulatorController` moves the tank along the route in XZ only; the scene owns the height: `FindTopGroundPosition<Triangle>` picks the Y at the tank's XZ (if picking fails, the last valid ground position is kept) and the hull rests on the slope with `SetNormal` over the triangle normal interpolated with the previous one (`GroundNormalInterpolation`), always after the controller's yaw.
- **`TankManipulatorController`** (tank-style movement, in `Samples/03 TerrainSamples/SceneGroups/TankManipulatorController.cs`):
  - *Orientation*: only in the XZ plane, over normalized directions with `Vector3.AngleSigned` — neither the tank's tilt nor the target's height interfere. Heading is taken from the manipulator's `Backward` axis (the visual front that `RotateTo` aligns; `Forward` points the opposite way).
  - *Stop and turn at the corner*: the tank never crosses a corner misaligned — when less than one frame of distance remains, it stops exactly on it (`pathTime` is set to the corner arc) and turns in place slowly (`TurnRate = 0.008` rad/frame ≈ 0.46°) towards the next route point (lookahead; fallback: the target) and, once aligned below `TurnReleaseThreshold` (0.04 rad — hysteresis so a slight drift does not re-trigger the brake), continues. This avoids *strafe*: sliding sideways along the route direction without turning until stopping. If heading deviates from the route while moving by more than `TurnTriggerThreshold` (0.08 rad ≈ 4.6°), it also brakes: it stops where it is and turns in place. Standing still and misaligned, they turn in place at the same slow rate.
  - *Acceleration*: towards `MaximumSpeed` with `Acceleration`; inside `SlowDownRadius` the target speed is reduced linearly until stopping at `ArriveRadius × StopRadiusFraction (0.5)` — inside the arrive area, not at the exact target.
  - *Arrival*: distance ≤ `ArriveRadius` and speed ≤ `StopThreshold` ⇒ `Clear()` ⇒ event `PathEnd`: the tank stops inside its arrive area, without needing to reach the exact target point; the scene responds with `pathGroup.NotifyArrived(id, position)` so the next request starts from the real position.
- Debug: each frame draws each tank's route in cyan from start to end (`pathGroup.TryGetRoute(id, out start, out corners, out target)`: fixed start point — where the tank was when the route was requested, it does not follow its live position — → corners → target), with each point projected to the picked ground position (if a point has no valid ground the whole route is omitted), alongside the white triangle of the clicked point and the red cross. It also marks per tank in green its **arrive area** and in yellow the **slow-down start** (radii `ArriveRadiusFactor × Radius` / `SlowDownRadiusFactor × Radius`), centered on each agent's route target (`TryGetRoute`): areas are optional per agent (`SetAreas`), so only those of agents with configured radii are drawn.
- Tuning (scene constants applied to the controller): `MaximumSpeed = 7.5 × TankSpeedBoost (1.25)`, `ArriveRadius = Radius × ArriveRadiusFactor (1.5)`, `SlowDownRadius = Radius × SlowDownRadiusFactor (2)`.
- Input: click ⇒ `pathGroup.RequestMove(pos)` (whole group, formation preserved); `Shift + click` ⇒ `pathGroup.RequestMove(agentId, pos)` (only that tank).

### 4.3 Sample `SceneNavMeshTest` (`Samples/03 TerrainSamples/SceneNavMeshTest`)

This sample uses the typed Recast API directly (it predates the backend abstraction: `Player : GraphAgentType`, `Crowd`, `GroupManager<CrowdAgentSettings>`) and remains valid. It exposes groups as UI states (`States.Group`, `States.GroupSettings`, `States.GroupAddAgents`, `States.GroupMoveTarget`):

- The crowd is created lazily with the graph already built: `crowd = new((Graph)NavigationGraph, new(agent, 10));` and registered with `crowdManager.Add(crowd)`.
- **Group Settings**: `GroupEditor` edits a `CrowdAgentSettings` (acceleration, speed, collision/optimization factors, avoidance, separation…) and applies `crowd.UpdateSettings(crowdAgentSettings)`.
- **Add Agents**: on click, `crowd.TryAddAgent(r.PickingResult.Position, out _)`.
- **Move Target**: on click, `crowd.RequestMove(r.PickingResult.Position)`.
- **Drawing**: `crowd.TryGetTarget(out target)` (target sphere) and `crowd.GetPositions()` (agents).

### 4.4 Tests

`Tests/Engine.PathFindingTests/GroupTests.cs` covers the generic contract with test doubles (`TestHelpers.cs`):

- `FakeAgentSettings : IGroupAgentSettings` and `FakeGroup : IGroup<FakeAgentSettings>` implement the contracts without navmesh.
- `GroupManagerUpdatesAllGroups` verifies that `manager.Update` calls all groups with the same `IGameTime`.
- `GroupManagerWithoutGroups_UpdateIsNoOp` verifies that an empty manager does not touch time.
- `GroupManagerRemove_StopsUpdatingRemovedGroup` verifies that an unregistered group stops receiving `Update`.
- `GroupSettingsProperties` verifies `Agent`/`MaxAgents`.

Detour integration tests are in `Tests/Engine.PathFinding.RecastNavigationTests/Detour/Crowds/CrowdTests.cs` (`Crowd` simulation) and `Tests/Engine.PathFinding.RecastNavigationTests/Detour/Crowds/PathGroupTests.cs` (route assignment, formation preservation, `NotifyArrived` → `IsMoving`, optional areas: disabled by default, `NotifyPosition` → `IsInArriveArea`/`IsInSlowDownArea`, inactive after arrival) and events `Arrived`/`Stopped`).

The backend abstraction is covered by `Tests/Engine.PathFindingTests/GamePathFinderManagerTests.cs` (register/use/duplicate/names, `NotSupportedException` for groups), `Tests/Engine.PathFindingTests/PathFinderSettingsTests.cs` (parameter bag `Set`/`Get`/`Has`/`Remove`, `ApplyParameters` conversion), `Tests/Engine.PathFinding.RecastNavigationTests/RecastNavigationPathFinderTests.cs` (settings, geometry input, managed/custom group full flow) and `Tests/Engine.PathFinding.AStarTests/AStarPathFinderTests.cs` (groups throw `NotSupportedException`).

## 5. Notes and limitations

- `TryAddAgent` returns `false` when the group is full (`MaxAgents` from `GroupSettings`/`CrowdParameters`).
- `TryGetPosition(id)` returns `false` if the id does not exist; `TryGetTarget()` returns `false` if there is no target. There are no sentinel values.
- `IsMoving` is part of `IGroupCustom` (implemented by `PathGroup`): `true` while any agent has a requested target without having arrived (`Arrived` event when all are in their arrive areas). `Crowd` does not expose it — like original Detour, the consumer inspects agent state.
- `Crowd` requires the agent type to be registered in the graph (`graph.CreateAgentQuery(agent)`); if there is no associated query, the constructor throws `ArgumentNullException`.
- The non-generic `GroupManager` accepts any `IGroup`; the generic `GroupManager<TAgentSettings>` requires all registered groups to share the same settings type (typically `CrowdAgentSettings`).
- Backends that do not support groups throw `NotSupportedException` from `CreateGroupManaged`/`CreateGroupCustom` (AStar currently); `SupportsGroups` tells the consumer upfront.
- Local simulation (steering, avoidance, separation) belongs to `Crowd`; routes are served by the Recast navmesh through its `PathQueue`.
- `PathGroup` **does not separate agents**: there is no avoidance or collision resolution between group members. If that local behavior is needed, use `Crowd`; if movement controlled by external controllers is wanted (e.g. tank-like rules), use `PathGroup` + per-agent controllers.
- `PathGroup.TryGetRoutePath` returns `false` as soon as the agent arrived (after `NotifyArrived`); the route consumer must `Clear()` its controller on arrival (event `PathEnd`).