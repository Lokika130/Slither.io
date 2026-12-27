# NEXUS SLITHER.IO v1.0 — ONLINE MULTIPLAYER

NEXUS SLITHER.IO is a Windows snake-arena game with a real-time online multiplayer server.

## Multiplayer
- Players connect to the same public WebSocket server.
- Works over Wi-Fi, wired internet, and mobile data (4G/5G).
- Server-authoritative movement, food, growth, boost cost, collisions, and live ranking.
- Computer-controlled bots share the arena with human players.
- Up to 24 connected human players per server instance.

## Deploy the server on Render
1. Create or sign in to your Render account.
2. Choose **New + → Blueprint** and connect this GitHub repository.
3. Render reads `render.yaml` and creates the `nexus-slither-server` web service.
4. Wait for the service to finish deploying.
5. Open the service's **Settings** or overview and copy its public URL, for example `https://YOUR-SERVICE.onrender.com`.
6. In the game, use the matching WebSocket address: `wss://YOUR-SERVICE.onrender.com/game`.

The free Render service may sleep after inactivity, so the first connection after a quiet period can take a little longer. The game server must be deployed and running for online matches to work.

## Play
1. Download and extract `NEXUS_SLITHER_v1.0_Windows.zip`.
2. Run `NEXUS_SLITHER.exe`.
3. Enter your player name and the server WebSocket URL.
4. Move the mouse to steer.
5. Hold the left mouse button or SPACE to boost. Boosting consumes body segments.
6. Eat 3 foods to gain 1 body segment.
7. Press keys 1–7 to change your snake's color.

## Build locally
Requires the .NET 8 SDK on Windows:
```powershell
dotnet publish src/NexusSlither.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true -o publish
```

## Server locally
Requires Node.js 22 or later:
```powershell
cd server
npm install
npm start
```
The local WebSocket endpoint is `ws://localhost:10000/game`.

## Project contents
- `src/NexusSlither.cs`: Windows game client.
- `server/server.js`: authoritative multiplayer server.
- `render.yaml`: Render deployment blueprint.
- `.github/workflows/release.yml`: Windows build and GitHub Release workflow.

