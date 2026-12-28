"use strict";

const http = require("http");
const { WebSocketServer, WebSocket } = require("ws");

const PORT = Number(process.env.PORT || 10000);
const WORLD = 4200;
const MAX_PLAYERS = 24;
const BOT_COUNT = 8;
const TICK_MS = 33;
const FOOD_TARGET = 520;
const COLORS = ["#28beff", "#ff4f9a", "#75e05b", "#ffd447", "#a879ff", "#ff7048", "#36e0d0"];

const server = http.createServer((req, res) => {
  if (req.url === "/health" || req.url === "/") {
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ ok: true, game: "NEXUS SLITHER.IO", version: "1.0.0", players: players.size }));
    return;
  }
  res.writeHead(404);
  res.end("Not found");
});

const wss = new WebSocketServer({ server, path: "/game" });
const players = new Map();
const bots = [];
let foods = [];
let nextId = 1;
let tickNumber = 0;

const rand = (min, max) => min + Math.random() * (max - min);
const distance2 = (a, b) => (a.x - b.x) ** 2 + (a.y - b.y) ** 2;
const wrapAngle = a => {
  while (a > Math.PI) a -= Math.PI * 2;
  while (a < -Math.PI) a += Math.PI * 2;
  return a;
};

function makeSnake(id, name, color, isBot) {
  const x = rand(350, WORLD - 350);
  const y = rand(350, WORLD - 350);
  const angle = rand(-Math.PI, Math.PI);
  const body = [];
  for (let i = 0; i < 18; i++) body.push({ x: x - Math.cos(angle) * i * 2.65, y: y - Math.sin(angle) * i * 2.65 });
  return {
    id, name, color, isBot, body, angle, spawnUntil: Date.now() + 3000,
    alive: true, foodsEaten: 0, score: 0, boostTicks: 0, lastInput: Date.now()
  };
}

function addFood(x, y, color) {
  foods.push({
    x: x === undefined ? rand(40, WORLD - 40) : x,
    y: y === undefined ? rand(40, WORLD - 40) : y,
    color: color || COLORS[Math.floor(Math.random() * COLORS.length)]
  });
}

function nearestFood(x, y) {
  let best = null;
  let bestD = Infinity;
  for (const food of foods) {
    const d = (food.x - x) ** 2 + (food.y - y) ** 2;
    if (d < bestD) { bestD = d; best = food; }
  }
  return best;
}

function kill(snake) {
  if (!snake.alive) return;
  snake.alive = false;
  if (!snake.isBot) {
    const client = [...wss.clients].find(c => c.playerId === snake.id);
    if (client && client.readyState === WebSocket.OPEN)
      client.send(JSON.stringify({ type: "eliminated" }));
  }
  for (let i = 0; i < snake.body.length; i += 2) {
    const p = snake.body[i];
    addFood(p.x, p.y, snake.color);
  }
}

function updateSnake(snake) {
  if (!snake.alive || !snake.body.length) return;
  const head = snake.body[0];

  if (snake.isBot) {
    const target = nearestFood(head.x, head.y);
    if (target) {
      const wanted = Math.atan2(target.y - head.y, target.x - head.x);
      snake.angle += Math.max(-0.075, Math.min(0.075, wrapAngle(wanted - snake.angle)));
    }
    if (Math.random() < 0.018) snake.angle += rand(-0.35, 0.35);
  }

  const boosting = !snake.isBot && snake.boostTicks > 0 && snake.body.length > 19;
  const speed = boosting ? 4.0 : 2.65;
  const nx = head.x + Math.cos(snake.angle) * speed;
  const ny = head.y + Math.sin(snake.angle) * speed;

  if (nx < 25 || ny < 25 || nx > WORLD - 25 || ny > WORLD - 25) {
    if (snake.isBot) {
      snake.angle += Math.PI * 0.8;
      return;
    }
    kill(snake);
    return;
  }

  snake.body.unshift({ x: nx, y: ny });
  const targetLength = 18 + Math.floor(snake.foodsEaten / 3);
  if (snake.body.length > targetLength) snake.body.pop();

  if (boosting && tickNumber % 7 === 0) {
    if (snake.body.length > 19) {
      const dropped = snake.body.pop();
      addFood(dropped.x, dropped.y, snake.color);
    }
  }

  if (snake.boostTicks > 0) snake.boostTicks--;

  for (let i = foods.length - 1; i >= 0; i--) {
    const f = foods[i];
    if ((nx - f.x) ** 2 + (ny - f.y) ** 2 < 150) {
      foods.splice(i, 1);
      snake.foodsEaten++;
      snake.score++;
      if (foods.length < FOOD_TARGET) addFood();
    }
  }
}

function checkCollisions() {
  const all = [...players.values(), ...bots];
  for (const snake of all) {
    if (!snake.alive || !snake.body.length || Date.now() < snake.spawnUntil) continue;
    const head = snake.body[0];
    for (const other of all) {
      if (other === snake || !other.alive || !other.body.length || Date.now() < other.spawnUntil) continue;
      const start = 3;
      for (let i = start; i < other.body.length; i += 2) {
        if (distance2(head, other.body[i]) < 64) {
          kill(snake);
          break;
        }
      }
      if (!snake.alive) break;
    }
  }
}

function publicState() {
  const all = [...players.values(), ...bots].filter(s => s.alive);
  all.sort((a, b) => b.body.length - a.body.length);
  return {
    type: "state",
    players: all.map(s => ({
      id: s.id, name: s.name, color: s.color, score: s.score,
      body: s.body.map(p => [Math.round(p.x), Math.round(p.y)])
    })),
    foods: foods.map(f => [Math.round(f.x), Math.round(f.y), f.color]),
    world: WORLD,
    online: players.size
  };
}

function broadcast() {
  const message = JSON.stringify(publicState());
  for (const client of wss.clients) {
    if (client.readyState === WebSocket.OPEN && client.playerId) client.send(message);
  }
}

for (let i = 0; i < BOT_COUNT; i++) bots.push(makeSnake("bot-" + (i + 1), "BOT " + (i + 1), COLORS[i % COLORS.length], true));
for (let i = 0; i < FOOD_TARGET; i++) addFood();

wss.on("connection", socket => {
  if (players.size >= MAX_PLAYERS) {
    socket.send(JSON.stringify({ type: "error", message: "Sala cheia. Tente novamente mais tarde." }));
    socket.close(1013, "Server full");
    return;
  }

  socket.isAlive = true;
  socket.on("pong", () => { socket.isAlive = true; });

  socket.on("message", raw => {
    let data;
    try { data = JSON.parse(raw.toString()); } catch { return; }

    if (data.type === "join" && !socket.playerId) {
      const name = String(data.name || "JOGADOR").replace(/[<>\u0000-\u001f]/g, "").trim().slice(0, 16) || "JOGADOR";
      const colorIndex = Math.max(0, Math.min(COLORS.length - 1, Number(data.color) || 0));
      const id = "p-" + nextId++;
      const snake = makeSnake(id, name, COLORS[colorIndex], false);
      players.set(id, snake);
      socket.playerId = id;
      socket.send(JSON.stringify({ type: "joined", id, world: WORLD }));
      socket.send(JSON.stringify(publicState()));
      return;
    }

    if (data.type === "color" && socket.playerId) {
      const snake = players.get(socket.playerId);
      const colorIndex = Math.max(0, Math.min(COLORS.length - 1, Number(data.color) || 0));
      if (snake) snake.color = COLORS[colorIndex];
      return;
    }

    if (data.type === "input" && socket.playerId) {
      const snake = players.get(socket.playerId);
      if (!snake || !snake.alive) return;
      const angle = Number(data.angle);
      if (Number.isFinite(angle)) snake.angle = Math.max(-Math.PI, Math.min(Math.PI, angle));
      if (data.boost === true) snake.boostTicks = 5;
      return;
    }
  });

  socket.on("close", () => {
    if (socket.playerId) {
      const snake = players.get(socket.playerId);
      if (snake) kill(snake);
      players.delete(socket.playerId);
    }
  });
  socket.on("error", () => {});
});

const gameTimer = setInterval(() => {
  tickNumber++;
  for (const snake of players.values()) updateSnake(snake);
  for (const snake of bots) updateSnake(snake);
  checkCollisions();
  for (const [id, snake] of players) if (!snake.alive) players.delete(id);
  for (let i = bots.length - 1; i >= 0; i--) {
    if (!bots[i].alive) bots.splice(i, 1);
  }
  while (bots.length < BOT_COUNT) {
    const i = bots.length + 1;
    bots.push(makeSnake("bot-" + nextId++, "BOT " + i, COLORS[Math.floor(Math.random() * COLORS.length)], true));
  }
  while (foods.length < FOOD_TARGET) addFood();
  if (tickNumber % 4 === 0) broadcast();
}, TICK_MS);

const heartbeat = setInterval(() => {
  for (const socket of wss.clients) {
    if (socket.isAlive === false) { socket.terminate(); continue; }
    socket.isAlive = false;
    socket.ping();
  }
}, 30000);

server.listen(PORT, "0.0.0.0", () => {
  console.log("NEXUS SLITHER multiplayer server listening on " + PORT);
});

function shutdown() {
  clearInterval(gameTimer);
  clearInterval(heartbeat);
  for (const socket of wss.clients) socket.close(1001, "Server shutting down");
  server.close(() => process.exit(0));
  setTimeout(() => process.exit(0), 3000).unref();
}
process.on("SIGTERM", shutdown);
process.on("SIGINT", shutdown);
