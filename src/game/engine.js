// Motor del juego: funciones puras. reduce(estado, acción) -> { state } | { error }.
// El mismo motor corre en cada navegador; Firebase guarda el estado y serializa las acciones.
// action.now trae la hora (corregida con el reloj del servidor) para timers y subastas.

import {
  SQUARES, GROUPS, CARDS, BUYABLE, START_MONEY, SALARY, JAIL_POS, JAIL_FINE,
  TOKENS, COLORS, MAX_PLAYERS, MIN_PLAYERS, PORT_RENT, UTILITY_MULT,
  AUTO_END_MS, AUCTION_MS, AUCTION_EXTEND_MS, MORTGAGE_LAPS, STEP_MS, CARD_HOLD_MS, JUMP_MS,
  propertyRents, groupSquares, squaresOfType, fmt,
} from './board.js';

const LOG_LIMIT = 80;
let NOW = 0;

class GameError extends Error {}
const fail = (msg) => {
  throw new GameError(msg);
};

const rand = (n) => Math.floor(Math.random() * n);
const die = () => rand(6) + 1;
function shuffle(arr) {
  const a = [...arr];
  for (let i = a.length - 1; i > 0; i--) {
    const j = rand(i + 1);
    [a[i], a[j]] = [a[j], a[i]];
  }
  return a;
}

function log(s, m, extra = {}) {
  s.log.push({ t: NOW, m, ...extra });
}

function setPhase(s, phase) {
  s.phase = phase;
  s.phaseAt = NOW;
}

function newPlayer(s, id, name) {
  const usedT = new Set(s.players.map((p) => p.token));
  const usedC = new Set(s.players.map((p) => p.color));
  return {
    id, name,
    token: TOKENS.find((t) => !usedT.has(t)),
    color: COLORS.find((c) => !usedC.has(c)),
    money: START_MONEY, pos: 0, inJail: false, jailTurns: 0, jailCards: [],
    bankrupt: false, lastCreditor: null,
  };
}

function cleanName(name) {
  const n = String(name || '').trim().slice(0, 16);
  if (!n) fail('Escribe tu nombre.');
  return n;
}

export function createState({ code, playerId, name }) {
  const s = {
    code, status: 'lobby', hostId: playerId, players: [], props: {},
    turn: 0, phase: 'roll', phaseAt: NOW, dice: null, rollId: 0, doubles: 0, pending: null,
    decks: {
      fortuna: shuffle(CARDS.fortuna.map((_, i) => i)),
      cosas: shuffle(CARDS.cosas.map((_, i) => i)),
    },
    trade: null, auction: null, turnProposed: false,
    lastCard: null, lastLanded: null, lastRent: null, path: null, winner: null, log: [], rev: 1,
  };
  s.players.push(newPlayer(s, playerId, cleanName(name)));
  log(s, `${s.players[0].name} creó la sala ${code}.`);
  return s;
}

// ---------- helpers ----------
export const getPlayer = (s, id) => s.players.find((p) => p.id === id);
export const currentPlayer = (s) => s.players[s.turn];
const active = (s) => s.players.filter((p) => !p.bankrupt);

function requirePlaying(s) {
  if (s.status !== 'playing') fail('La partida no está en curso.');
}
function requireMe(s, a) {
  const p = getPlayer(s, a.playerId);
  if (!p) fail('No estás en esta sala.');
  if (p.bankrupt) fail('Quedaste en quiebra, solo puedes mirar.');
  return p;
}
function requireTurn(s, a) {
  requirePlaying(s);
  const p = requireMe(s, a);
  if (currentPlayer(s).id !== p.id) fail('No es tu turno.');
  return p;
}
function requireNoAuction(s) {
  if (s.auction) fail('Espera a que termine la subasta.');
}

export function ownsGroup(s, ownerId, group) {
  return groupSquares(group).every((i) => s.props[i] && s.props[i].owner === ownerId);
}
export function ownsAnyGroup(s, ownerId) {
  return Object.keys(GROUPS).some((g) => ownsGroup(s, ownerId, g));
}
export function allSold(s) {
  return SQUARES.every((sq, i) => !BUYABLE.has(sq.type) || s.props[i]);
}
export const propsOf = (s, id) =>
  Object.keys(s.props)
    .map(Number)
    .filter((i) => s.props[i].owner === id)
    .sort((a, b) => a - b);

// Ronda obligatoria de negocios: cuando el banco ya no tiene propiedades, quien no tiene
// ninguna zona completa debe proponer un intercambio antes de tirar los dados.
export function mustTradeNow(s, p) {
  if (!p || s.status !== 'playing' || s.phase !== 'roll') return false;
  if (currentPlayer(s).id !== p.id || s.turnProposed || s.trade || s.auction) return false;
  if (!allSold(s) || ownsAnyGroup(s, p.id)) return false;
  return p.money > 0 || propsOf(s, p.id).length > 0;
}

function groupHasHouses(s, group) {
  return groupSquares(group).some((i) => s.props[i] && s.props[i].houses > 0);
}

export function rentFor(s, idx, diceSum) {
  const sq = SQUARES[idx];
  const pr = s.props[idx];
  if (!pr || pr.mortgaged) return 0;
  if (sq.type === 'property') {
    const rents = propertyRents(sq);
    if (pr.houses > 0) return rents[pr.houses];
    return rents[0] * (ownsGroup(s, pr.owner, sq.group) ? 2 : 1);
  }
  if (sq.type === 'port') {
    const n = squaresOfType('port').filter((i) => s.props[i] && s.props[i].owner === pr.owner).length;
    return PORT_RENT[n];
  }
  if (sq.type === 'utility') {
    const n = squaresOfType('utility').filter((i) => s.props[i] && s.props[i].owner === pr.owner).length;
    const sum = diceSum || (s.dice ? s.dice[0] + s.dice[1] : 7);
    return sum * UTILITY_MULT[n];
  }
  return 0;
}

function pay(s, from, to, amount) {
  from.money -= amount;
  if (to) to.money += amount;
  if (from.money < 0) from.lastCreditor = to ? to.id : null;
}

function salary(s, p) {
  p.money += SALARY;
  log(s, `${p.name} pasa por la Salida y cobra ${fmt(SALARY)}.`);
  mortgageLap(s, p);
}

// Cada vez que el dueño pasa por la Salida, sus hipotecas suman una vuelta.
// A la tercera, si no la levantó, la propiedad se subasta entre los demás y él recibe la mitad.
function mortgageLap(s, p) {
  const due = [];
  for (const i of propsOf(s, p.id)) {
    const pr = s.props[i];
    if (!pr.mortgaged) continue;
    pr.laps = (pr.laps || 0) + 1;
    if (pr.laps >= MORTGAGE_LAPS) {
      due.push(i);
    } else if (pr.laps === MORTGAGE_LAPS - 1) {
      log(s, `⚠️ ${p.name}: a la hipoteca de ${SQUARES[i].name} le queda 1 vuelta. Levántala o se remata.`);
    }
  }
  for (const i of due) {
    delete s.props[i];
    log(s, `🏦 ${p.name} no levantó la hipoteca de ${SQUARES[i].name}: se remata entre los demás.`);
  }
  queueAuctions(s, due.map((square) => ({ square, seller: p.id })));
}

function sendToJail(s, p) {
  p.pos = JAIL_POS;
  p.inJail = true;
  p.jailTurns = 0;
  s.doubles = 0;
  s.lastLanded = JAIL_POS;
  addStop(s, p, { jump: true });
  log(s, `🚓 ${p.name} se va al calabozo.`);
}

// Recorrido de la jugada, para que cada navegador anime las paradas en orden
// (dados -> casilla de tarjeta -> viaje de la tarjeta).
function addStop(s, p, extra = {}) {
  if (!s.path || s.path.id !== s.rollId || s.path.player !== p.id) return;
  s.path.stops.push({ pos: p.pos, ...extra });
}

// Duración aproximada de la animación del recorrido, igual a la que hace cada navegador.
export function pathMs(path) {
  if (!path) return 0;
  let ms = 0;
  let pos = path.start;
  path.stops.forEach((st, k) => {
    if (st.jump) ms += JUMP_MS + STEP_MS;
    else {
      const fwd = (st.pos - pos + 40) % 40;
      const n = fwd >= 37 ? 40 - fwd : fwd;
      const ticks = fwd > 12 && fwd < 37 ? 12 + Math.ceil((n - 12) / 2) : n;
      ms += (ticks + 1) * STEP_MS;
    }
    if (st.card && k < path.stops.length - 1) ms += CARD_HOLD_MS;
    pos = st.pos;
  });
  return ms;
}

// Desde cuándo cuenta el fin de turno automático: después de la última acción y de la animación.
export function autoEndFrom(s) {
  const anim = s.path ? (s.path.at || 0) + pathMs(s.path) : 0;
  return Math.max(s.phaseAt || 0, anim);
}

function moveBy(s, p, steps, diceSum) {
  if (steps > 0 && p.pos + steps >= 40) salary(s, p);
  p.pos = (((p.pos + steps) % 40) + 40) % 40;
  addStop(s, p);
  land(s, p, diceSum);
}

function moveTo(s, p, to, diceSum) {
  if (to <= p.pos) salary(s, p);
  p.pos = to;
  addStop(s, p);
  land(s, p, diceSum);
}

function land(s, p, diceSum) {
  const sq = SQUARES[p.pos];
  s.lastLanded = p.pos;
  if (BUYABLE.has(sq.type)) {
    const pr = s.props[p.pos];
    if (!pr) {
      s.pending = { type: 'buy', square: p.pos };
      log(s, `${p.name} cae en ${sq.name} (en venta por ${fmt(sq.price)}).`);
    } else if (pr.owner === p.id) {
      log(s, `${p.name} cae en su propia propiedad, ${sq.name}.`);
    } else if (pr.mortgaged) {
      log(s, `${p.name} cae en ${sq.name}, pero está hipotecada: no paga.`);
    } else {
      const owner = getPlayer(s, pr.owner);
      const rent = rentFor(s, p.pos, diceSum);
      pay(s, p, owner, rent);
      s.lastRent = { rollId: s.rollId, payerId: p.id, ownerId: owner.id, square: p.pos, amount: rent };
      log(s, `${p.name} paga ${fmt(rent)} de arriendo a ${owner.name} por ${sq.name}.`);
    }
    return;
  }
  switch (sq.type) {
    case 'tax':
      pay(s, p, null, sq.amount);
      log(s, `${p.name} paga ${fmt(sq.amount)} de ${sq.name}.`);
      break;
    case 'card':
      drawCard(s, p, sq.deck, diceSum);
      break;
    case 'gotojail':
      log(s, `${p.name} cae en el ${sq.name}.`);
      sendToJail(s, p);
      break;
    case 'free':
      log(s, `${p.name} disfruta el ${sq.name}.`);
      break;
    case 'jail':
      log(s, `${p.name} pasa a visitar el calabozo.`);
      break;
    default:
      break;
  }
}

function drawCard(s, p, deckName, diceSum) {
  const deck = s.decks[deckName];
  const ci = deck.shift();
  const card = CARDS[deckName][ci];
  if (card.kind !== 'jailFree') deck.push(ci);
  s.lastCard = { deck: deckName, text: card.text, player: p.name, playerId: p.id, from: p.pos, rollId: s.rollId };
  if (s.path && s.path.id === s.rollId && s.path.stops.length) s.path.stops[s.path.stops.length - 1].card = true;
  log(s, `🃏 ${p.name} saca ${SQUARES.find((q) => q.deck === deckName).name}: "${card.text}"`);
  const others = active(s).filter((o) => o.id !== p.id);
  switch (card.kind) {
    case 'money':
      if (card.amount > 0) p.money += card.amount;
      else pay(s, p, null, -card.amount);
      break;
    case 'moveTo':
      moveTo(s, p, card.to, diceSum);
      break;
    case 'moveBy':
      moveBy(s, p, card.steps, diceSum);
      break;
    case 'jail':
      sendToJail(s, p);
      break;
    case 'jailFree':
      p.jailCards.push(deckName);
      break;
    case 'repairs': {
      let total = 0;
      for (const [idx, pr] of Object.entries(s.props)) {
        if (pr.owner !== p.id || SQUARES[idx].type !== 'property') continue;
        total += pr.houses === 5 ? card.hotel : pr.houses * card.house;
      }
      pay(s, p, null, total);
      log(s, `${p.name} paga ${fmt(total)} en reparaciones.`);
      break;
    }
    case 'payEach':
      others.forEach((o) => pay(s, p, o, card.amount));
      break;
    case 'collectEach':
      others.forEach((o) => pay(s, o, p, card.amount));
      break;
    default:
      break;
  }
}

function afterMove(s, p, again) {
  const canAgain = again && !p.inJail;
  if (s.pending) {
    s.pending.again = canAgain;
    setPhase(s, 'buy');
  } else {
    setPhase(s, canAgain ? 'roll' : 'end');
  }
}

function finishPending(s) {
  const again = s.pending && s.pending.again;
  s.pending = null;
  setPhase(s, again ? 'roll' : 'end');
}

function nextTurn(s) {
  s.doubles = 0;
  s.pending = null;
  s.turnProposed = false;
  if (active(s).length === 0) return;
  let i = s.turn;
  do {
    i = (i + 1) % s.players.length;
  } while (s.players[i].bankrupt);
  s.turn = i;
  setPhase(s, 'roll');
  log(s, `Turno de ${s.players[i].name}.`, { k: 'turn' });
}

function replaceId(s, oldId, newId) {
  for (const p of s.players) {
    if (p.id === oldId) p.id = newId;
    if (p.lastCreditor === oldId) p.lastCreditor = newId;
  }
  for (const pr of Object.values(s.props)) if (pr.owner === oldId) pr.owner = newId;
  if (s.hostId === oldId) s.hostId = newId;
  if (s.winner === oldId) s.winner = newId;
  if (s.trade) {
    if (s.trade.from === oldId) s.trade.from = newId;
    if (s.trade.to === oldId) s.trade.to = newId;
  }
  const au = s.auction;
  if (au) {
    if (au.bidder === oldId) au.bidder = newId;
    if (au.seller === oldId) au.seller = newId;
    au.passed = au.passed.map((x) => (x === oldId ? newId : x));
    au.queue.forEach((q) => q.seller === oldId && (q.seller = newId));
  }
}

function ownedProp(s, p, idx) {
  const pr = s.props[idx];
  if (!pr || pr.owner !== p.id) fail('Esa propiedad no es tuya.');
  return pr;
}

function tradeable(s, idx) {
  const sq = SQUARES[idx];
  return sq.type !== 'property' || !groupHasHouses(s, sq.group);
}

function cleanOffer(o) {
  const money = Math.max(0, Math.floor(Number(o && o.money) || 0));
  const props = Array.isArray(o && o.props) ? [...new Set(o.props.map(Number))] : [];
  return { money, props };
}
const offerEmpty = (o) => !o.money && !o.props.length;

// ---------- subastas ----------
// Cada subasta: { square, seller } — seller es el dueño de una hipoteca vencida (recibe 50%)
// o null si la propiedad viene de una quiebra (todo va al banco).
const bidders = (s, au) => active(s).filter((p) => p.id !== au.seller);

function openNextAuction(s, queue) {
  while (queue.length) {
    const { square, seller = null } = queue.shift();
    const sq = SQUARES[square];
    const au = {
      square, seller, queue, bid: 0, bidder: null, passed: [],
      min: Math.ceil(sq.price * 0.5), endsAt: NOW + AUCTION_MS,
    };
    if (!bidders(s, au).length) {
      log(s, `🔨 Nadie puede ofrecer por ${sq.name}: vuelve al banco.`);
      continue;
    }
    s.auction = au;
    log(s, `🔨 Se subasta ${sq.name}. Oferta mínima: ${fmt(au.min)}.`);
    return;
  }
  s.auction = null;
}

function queueAuctions(s, items) {
  if (!items.length) return;
  const list = items.map((x) => (typeof x === 'number' ? { square: x, seller: null } : x));
  if (s.auction) s.auction.queue.push(...list);
  else openNextAuction(s, list);
}

function closeAuctionNow(s) {
  const au = s.auction;
  const sq = SQUARES[au.square];
  const winner = au.bidder && getPlayer(s, au.bidder);
  if (winner && !winner.bankrupt && winner.money >= au.bid) {
    winner.money -= au.bid;
    s.props[au.square] = { owner: winner.id, houses: 0, mortgaged: false };
    log(s, `🔨 ¡Vendida! ${winner.name} se queda con ${sq.name} por ${fmt(au.bid)}.`);
    const seller = au.seller && getPlayer(s, au.seller);
    if (seller && !seller.bankrupt) {
      const share = Math.floor(au.bid / 2);
      seller.money += share;
      log(s, `${seller.name} recibe ${fmt(share)} (50% del remate).`);
    }
  } else {
    log(s, `🔨 Nadie ofreció por ${sq.name}: vuelve al banco.`);
  }
  openNextAuction(s, au.queue);
  s.phaseAt = NOW;
}

// Si todos los que pueden ofrecer ya pasaron (menos quien va ganando), se cierra al tiro.
function maybeCloseEarly(s) {
  const au = s.auction;
  const waiting = bidders(s, au).filter((p) => p.id !== au.bidder && !au.passed.includes(p.id));
  if (!waiting.length) closeAuctionNow(s);
}

// ---------- acciones ----------
const HANDLERS = {
  join(s, a) {
    if (getPlayer(s, a.playerId)) return;
    const name = cleanName(a.name);
    const same = s.players.find((p) => p.name.toLowerCase() === name.toLowerCase());
    if (s.status === 'lobby') {
      if (same) fail('Ese nombre ya está en uso en la sala.');
      if (s.players.length >= MAX_PLAYERS) fail('La sala está llena (máximo 6).');
      const p = newPlayer(s, a.playerId, name);
      s.players.push(p);
      log(s, `${p.token} ${p.name} entró a la sala.`);
      return;
    }
    if (!same) fail('La partida ya empezó. Para volver, entra con el mismo nombre que usabas.');
    replaceId(s, same.id, a.playerId);
    log(s, `${same.name} volvió a conectarse.`);
  },

  leave(s, a) {
    if (s.status !== 'lobby') fail('No puedes salir con la partida en curso: ríndete si quieres retirarte.');
    const p = getPlayer(s, a.playerId);
    if (!p) return;
    s.players = s.players.filter((x) => x.id !== p.id);
    if (s.hostId === p.id && s.players[0]) s.hostId = s.players[0].id;
    log(s, `${p.name} salió de la sala.`);
  },

  chooseToken(s, a) {
    if (s.status !== 'lobby') fail('La ficha se elige antes de empezar.');
    const p = getPlayer(s, a.playerId);
    if (!p) fail('No estás en esta sala.');
    if (!TOKENS.includes(a.token)) fail('Esa ficha no existe.');
    if (s.players.some((o) => o.id !== p.id && o.token === a.token)) fail('Otro jugador ya eligió esa ficha.');
    p.token = a.token;
  },

  start(s, a) {
    if (s.status !== 'lobby') fail('La partida ya empezó.');
    if (s.hostId !== a.playerId) fail('Solo quien creó la sala puede comenzar.');
    if (s.players.length < MIN_PLAYERS) fail('Se necesitan al menos 2 jugadores.');
    s.players = shuffle(s.players);
    s.status = 'playing';
    s.turn = 0;
    setPhase(s, 'roll');
    log(s, '¡Comienza la partida! El orden de turnos se sorteó.');
    log(s, `Turno de ${s.players[0].name}.`, { k: 'turn' });
  },

  roll(s, a) {
    const p = requireTurn(s, a);
    requireNoAuction(s);
    if (s.phase !== 'roll') fail(s.phase === 'buy' ? 'Primero decide si compras.' : 'Ya lanzaste los dados.');
    if (p.money < 0) fail('Tienes deudas: hipoteca o vende casas antes de seguir.');
    if (mustTradeNow(s, p)) fail('Ronda de negocios: propón un intercambio antes de tirar.');
    const d1 = die();
    const d2 = die();
    const sum = d1 + d2;
    const dbl = d1 === d2;
    s.dice = [d1, d2];
    s.rollId += 1;
    s.lastCard = null;
    s.lastRent = null;
    s.path = { id: s.rollId, player: p.id, start: p.pos, stops: [], at: NOW };
    log(s, `🎲 ${p.name} lanza ${d1} y ${d2}${dbl ? ' (¡dobles!)' : ''}.`);

    if (p.inJail) {
      if (dbl) {
        p.inJail = false;
        p.jailTurns = 0;
        log(s, `${p.name} sale del calabozo con dobles.`);
        moveBy(s, p, sum, sum);
      } else {
        p.jailTurns += 1;
        if (p.jailTurns >= 3) {
          pay(s, p, null, JAIL_FINE);
          p.inJail = false;
          p.jailTurns = 0;
          log(s, `${p.name} cumple su condena, paga ${fmt(JAIL_FINE)} y sale.`);
          moveBy(s, p, sum, sum);
        } else {
          log(s, `${p.name} sigue en el calabozo (intento ${p.jailTurns} de 3).`);
        }
      }
      afterMove(s, p, false);
      return;
    }

    if (dbl) {
      s.doubles += 1;
      if (s.doubles >= 3) {
        log(s, '¡Tres dobles seguidos! Sospechoso...');
        sendToJail(s, p);
        afterMove(s, p, false);
        return;
      }
    }
    moveBy(s, p, sum, sum);
    afterMove(s, p, dbl);
  },

  buy(s, a) {
    const p = requireTurn(s, a);
    if (s.phase !== 'buy' || !s.pending) fail('No hay nada que comprar ahora.');
    const sq = SQUARES[s.pending.square];
    if (p.money < sq.price) fail('No te alcanza la plata.');
    p.money -= sq.price;
    s.props[s.pending.square] = { owner: p.id, houses: 0, mortgaged: false };
    log(s, `🏷️ ${p.name} compra ${sq.name} por ${fmt(sq.price)}.`);
    finishPending(s);
  },

  pass(s, a) {
    const p = requireTurn(s, a);
    if (s.phase !== 'buy' || !s.pending) fail('No hay nada que decidir ahora.');
    log(s, `${p.name} no compra ${SQUARES[s.pending.square].name}.`);
    finishPending(s);
  },

  endTurn(s, a) {
    const p = requireTurn(s, a);
    requireNoAuction(s);
    if (s.phase === 'buy') fail('Primero decide si compras.');
    if (s.phase !== 'end') fail('Todavía te toca lanzar los dados.');
    if (p.money < 0) fail('Tienes deudas: hipoteca, vende casas o declárate en quiebra.');
    nextTurn(s);
  },

  // Cualquier navegador puede pedirlo; solo se aplica si el jugador lleva 5 s sin hacer nada.
  autoEnd(s) {
    requirePlaying(s);
    requireNoAuction(s);
    const p = currentPlayer(s);
    if (s.phase !== 'end' || p.money < 0) fail('El turno no se puede terminar solo.');
    if (NOW < autoEndFrom(s) + AUTO_END_MS - 300) fail('Todavía no.');
    log(s, `⏱️ Se terminó el turno de ${p.name} automáticamente.`);
    nextTurn(s);
  },

  payJail(s, a) {
    const p = requireTurn(s, a);
    if (!p.inJail || s.phase !== 'roll') fail('No estás en el calabozo.');
    if (p.money < JAIL_FINE) fail('No te alcanza para la fianza.');
    p.money -= JAIL_FINE;
    p.inJail = false;
    p.jailTurns = 0;
    log(s, `${p.name} paga ${fmt(JAIL_FINE)} de fianza y sale del calabozo.`);
  },

  useJailCard(s, a) {
    const p = requireTurn(s, a);
    if (!p.inJail || s.phase !== 'roll') fail('No estás en el calabozo.');
    if (!p.jailCards.length) fail('No tienes tarjeta para salir.');
    const deck = p.jailCards.pop();
    s.decks[deck].push(CARDS[deck].findIndex((c) => c.kind === 'jailFree'));
    p.inJail = false;
    p.jailTurns = 0;
    log(s, `${p.name} usa su tarjeta y sale del calabozo.`);
  },

  build(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const pr = ownedProp(s, p, a.square);
    const sq = SQUARES[a.square];
    if (sq.type !== 'property') fail('Aquí no se puede construir.');
    const group = groupSquares(sq.group);
    if (!ownsGroup(s, p.id, sq.group)) fail(`Necesitas toda la zona ${GROUPS[sq.group].name} para construir.`);
    if (group.some((i) => s.props[i].mortgaged)) fail('Hay propiedades hipotecadas en la zona.');
    if (pr.houses >= 5) fail('Ya tiene edificio.');
    const min = Math.min(...group.map((i) => s.props[i].houses));
    if (pr.houses > min) fail('Construye parejo: primero en las otras propiedades de la zona.');
    const cost = GROUPS[sq.group].house;
    if (p.money < cost) fail('No te alcanza la plata.');
    p.money -= cost;
    pr.houses += 1;
    log(s, `🏠 ${p.name} construye ${pr.houses === 5 ? 'un edificio' : 'una casa'} en ${sq.name}.`);
  },

  sellHouse(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const pr = ownedProp(s, p, a.square);
    const sq = SQUARES[a.square];
    if (sq.type !== 'property' || pr.houses === 0) fail('No hay casas que vender.');
    const max = Math.max(...groupSquares(sq.group).map((i) => s.props[i].houses));
    if (pr.houses < max) fail('Vende parejo: primero en las propiedades con más casas.');
    const refund = GROUPS[sq.group].house / 2;
    pr.houses -= 1;
    p.money += refund;
    log(s, `${p.name} vende una construcción en ${sq.name} por ${fmt(refund)}.`);
  },

  mortgage(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const pr = ownedProp(s, p, a.square);
    const sq = SQUARES[a.square];
    if (pr.mortgaged) fail('Ya está hipotecada.');
    if (sq.type === 'property' && groupHasHouses(s, sq.group)) fail('Primero vende las casas de la zona.');
    pr.mortgaged = true;
    pr.laps = 0;
    p.money += sq.price / 2;
    log(s, `${p.name} hipoteca ${sq.name} y recibe ${fmt(sq.price / 2)}.`);
  },

  unmortgage(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const pr = ownedProp(s, p, a.square);
    const sq = SQUARES[a.square];
    if (!pr.mortgaged) fail('No está hipotecada.');
    const cost = unmortgageCost(sq);
    if (p.money < cost) fail('No te alcanza la plata.');
    pr.mortgaged = false;
    delete pr.laps;
    p.money -= cost;
    log(s, `${p.name} levanta la hipoteca de ${sq.name} pagando ${fmt(cost)}.`);
  },

  bankrupt(s, a) {
    requirePlaying(s);
    const actor = requireMe(s, a);
    const target = a.target ? getPlayer(s, a.target) : actor;
    if (!target || target.bankrupt) fail('Ese jugador ya no está en juego.');
    if (target.id !== actor.id && s.hostId !== actor.id) fail('Solo el anfitrión puede sacar a otro jugador.');
    const owned = propsOf(s, target.id);
    owned.forEach((i) => delete s.props[i]);
    for (const deck of target.jailCards) s.decks[deck].push(CARDS[deck].findIndex((c) => c.kind === 'jailFree'));
    target.jailCards = [];
    target.bankrupt = true;
    target.money = 0;
    target.inJail = false;
    if (s.trade && (s.trade.from === target.id || s.trade.to === target.id)) s.trade = null;
    if (s.auction && s.auction.bidder === target.id) {
      s.auction.bid = 0;
      s.auction.bidder = null;
    }
    if (s.auction && s.auction.seller === target.id) s.auction.seller = null;
    log(s, `💸 ${target.name} queda en quiebra.`);
    const left = active(s);
    if (left.length === 1) {
      s.status = 'ended';
      s.winner = left[0].id;
      s.pending = null;
      s.auction = null;
      log(s, `🏆 ¡${left[0].name} gana la partida y se queda con el fundo!`);
      return;
    }
    queueAuctions(s, owned);
    if (s.auction) maybeCloseEarly(s);
    if (currentPlayer(s).id === target.id) nextTurn(s);
  },

  bid(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const au = s.auction;
    if (!au) fail('No hay subasta.');
    if (NOW > au.endsAt) fail('La subasta ya cerró.');
    if (au.seller === p.id) fail('No puedes ofrecer por tu propia propiedad rematada.');
    if (au.passed.includes(p.id)) fail('Ya pasaste en esta subasta.');
    const amount = Math.floor(Number(a.amount) || 0);
    const minimum = au.bidder ? au.bid + 1 : au.min;
    if (amount < minimum) fail(`La oferta mínima es ${fmt(minimum)}.`);
    if (p.money < amount) fail('No te alcanza la plata.');
    au.bid = amount;
    au.bidder = p.id;
    au.endsAt = Math.max(au.endsAt, NOW + AUCTION_EXTEND_MS);
    log(s, `🔨 ${p.name} ofrece ${fmt(amount)} por ${SQUARES[au.square].name}.`);
    maybeCloseEarly(s);
  },

  auctionPass(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    const au = s.auction;
    if (!au) fail('No hay subasta.');
    if (au.seller === p.id) fail('Esta subasta no es para ti.');
    if (au.bidder === p.id) fail('Vas ganando: no puedes pasar.');
    if (au.passed.includes(p.id)) return;
    au.passed.push(p.id);
    log(s, `${p.name} pasa en la subasta de ${SQUARES[au.square].name}.`);
    maybeCloseEarly(s);
  },

  closeAuction(s) {
    requirePlaying(s);
    const au = s.auction;
    if (!au) fail('No hay subasta.');
    if (NOW < au.endsAt - 300) fail('La subasta sigue abierta.');
    closeAuctionNow(s);
  },

  proposeTrade(s, a) {
    requirePlaying(s);
    const p = requireMe(s, a);
    if (s.trade) fail('Ya hay un intercambio pendiente.');
    const to = getPlayer(s, a.to);
    if (!to || to.bankrupt || to.id === p.id) fail('Elige otro jugador.');
    const give = cleanOffer(a.give);
    const get = cleanOffer(a.get);
    if (offerEmpty(give) || offerEmpty(get)) fail('Un intercambio necesita algo de ambos lados: no se vale pedir a cambio de nada.');
    validateOffer(s, p, give);
    validateOffer(s, to, get);
    s.trade = { from: p.id, to: to.id, give, get };
    if (currentPlayer(s).id === p.id) s.turnProposed = true;
    log(s, `🤝 ${p.name} le propone un intercambio a ${to.name}.`);
  },

  acceptTrade(s, a) {
    requirePlaying(s);
    const t = s.trade;
    if (!t) fail('No hay intercambio pendiente.');
    if (t.to !== a.playerId) fail('Esta oferta no es para ti.');
    const from = getPlayer(s, t.from);
    const to = getPlayer(s, t.to);
    validateOffer(s, from, t.give);
    validateOffer(s, to, t.get);
    from.money += t.get.money - t.give.money;
    to.money += t.give.money - t.get.money;
    t.give.props.forEach((i) => (s.props[i].owner = to.id));
    t.get.props.forEach((i) => (s.props[i].owner = from.id));
    [...t.give.props, ...t.get.props].forEach((i) => s.props[i].mortgaged && (s.props[i].laps = 0));
    s.trade = null;
    log(s, `✅ ${to.name} acepta el intercambio con ${from.name}.`);
  },

  rejectTrade(s, a) {
    const t = s.trade;
    if (!t) fail('No hay intercambio pendiente.');
    if (t.to !== a.playerId && t.from !== a.playerId) fail('Esta oferta no es tuya.');
    const who = getPlayer(s, a.playerId);
    s.trade = null;
    log(s, t.from === a.playerId ? `${who.name} retira su oferta.` : `❌ ${who.name} rechaza el intercambio.`);
  },

  chat(s, a) {
    const p = getPlayer(s, a.playerId);
    if (!p) fail('No estás en esta sala.');
    const text = String(a.text || '').trim().slice(0, 200);
    if (!text) return;
    log(s, text, { k: 'chat', by: p.name, color: p.color });
  },
};

function validateOffer(s, p, offer) {
  if (p.money < offer.money) fail(`${p.name} no tiene ${fmt(offer.money)}.`);
  for (const i of offer.props) {
    const pr = s.props[i];
    if (!pr || pr.owner !== p.id) fail(`${SQUARES[i] ? SQUARES[i].name : 'Esa propiedad'} ya no es de ${p.name}.`);
    if (!tradeable(s, i)) fail(`${SQUARES[i].name} tiene casas en su zona: véndelas antes de cambiarla.`);
  }
}

export const unmortgageCost = (sq) => Math.ceil((sq.price / 2) * 1.1);

// Acciones que no cuentan como "hacer algo" para el temporizador de fin de turno.
const PASSIVE = new Set(['chat', 'autoEnd', 'closeAuction', 'join', 'auctionPass']);

export function reduce(prev, action) {
  NOW = Number(action.now) || Date.now();
  try {
    if (action.type === 'create') {
      if (prev) return { error: 'Esa sala ya existe, intenta de nuevo.' };
      return { state: createState(action) };
    }
    if (!prev) return { error: 'La sala no existe.' };
    const handler = HANDLERS[action.type];
    if (!handler) return { error: 'Acción desconocida.' };
    const s = JSON.parse(JSON.stringify(prev));
    const cur = s.status === 'playing' && currentPlayer(s);
    handler(s, action);
    if (cur && cur.id === action.playerId && !PASSIVE.has(action.type) && s.phase === 'end') s.phaseAt = NOW;
    s.rev = (s.rev || 0) + 1;
    if (s.log.length > LOG_LIMIT) s.log = s.log.slice(-LOG_LIMIT);
    return { state: s };
  } catch (e) {
    if (e instanceof GameError) return { error: e.message };
    console.error(e);
    return { error: 'Error inesperado: ' + e.message };
  }
}
