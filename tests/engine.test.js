import { test } from 'node:test';
import assert from 'node:assert/strict';
import { reduce, mustTradeNow, pathMs } from '../src/game/engine.js';
import { SQUARES } from '../src/game/board.js';

function apply(s, a) {
  const r = reduce(s, a);
  if (r.error) throw new Error(`${a.type}: ${r.error}`);
  return r.state;
}

function newGame(n = 3) {
  let s = apply(null, { type: 'create', code: 'ABCD', playerId: 'p0', name: 'Ana' });
  for (let i = 1; i < n; i++) s = apply(s, { type: 'join', playerId: 'p' + i, name: 'J' + i });
  return apply(s, { type: 'start', playerId: 'p0' });
}

test('crear, unirse y empezar', () => {
  const s = newGame(3);
  assert.equal(s.status, 'playing');
  assert.equal(s.players.length, 3);
  assert.equal(reduce(s, { type: 'roll', playerId: s.players[1].id }).error, 'No es tu turno.');
});

test('no se puede repetir nombre en el lobby', () => {
  const s = apply(null, { type: 'create', code: 'ABCD', playerId: 'p0', name: 'Ana' });
  assert.match(reduce(s, { type: 'join', playerId: 'p1', name: 'ana' }).error, /en uso/);
});

test('reconectar con el mismo nombre recupera el puesto', () => {
  let s = newGame(2);
  const old = s.players.find((p) => p.name === 'J1');
  s.props[1] = { owner: old.id, houses: 0, mortgaged: false };
  s = apply(s, { type: 'join', playerId: 'nuevo', name: 'J1' });
  assert.ok(s.players.find((p) => p.id === 'nuevo'));
  assert.equal(s.props[1].owner, 'nuevo');
});

test('construir exige la zona completa y parejo', () => {
  let s = newGame(2);
  const me = s.players[0].id;
  s.props[1] = { owner: me, houses: 0, mortgaged: false };
  assert.match(reduce(s, { type: 'build', playerId: me, square: 1 }).error, /toda la zona/);
  s.props[3] = { owner: me, houses: 0, mortgaged: false };
  s = apply(s, { type: 'build', playerId: me, square: 1 });
  assert.match(reduce(s, { type: 'build', playerId: me, square: 1 }).error, /parejo/);
  s = apply(s, { type: 'build', playerId: me, square: 3 });
  assert.equal(s.props[1].houses + s.props[3].houses, 2);
});

test('intercambio de propiedad por plata', () => {
  let s = newGame(2);
  const [a, b] = s.players.map((p) => p.id);
  s.props[39] = { owner: a, houses: 0, mortgaged: false };
  s = apply(s, { type: 'proposeTrade', playerId: a, to: b, give: { money: 0, props: [39] }, get: { money: 500, props: [] } });
  s = apply(s, { type: 'acceptTrade', playerId: b });
  assert.equal(s.props[39].owner, b);
  assert.equal(s.players.find((p) => p.id === a).money, 2000);
});

test('no se permite pedir algo a cambio de nada', () => {
  let s = newGame(2);
  const [a, b] = s.players.map((p) => p.id);
  s.props[39] = { owner: b, houses: 0, mortgaged: false };
  const r = reduce(s, { type: 'proposeTrade', playerId: a, to: b, give: { money: 0, props: [] }, get: { money: 0, props: [39] } });
  assert.match(r.error, /ambos lados/);
});

test('quiebra: las propiedades se subastan desde el 50%', () => {
  let s = newGame(3);
  const [a, b, c] = s.players.map((p) => p.id);
  s.props[39] = { owner: a, houses: 2, mortgaged: false };
  s.props[1] = { owner: a, houses: 0, mortgaged: false };
  s = apply(s, { type: 'bankrupt', playerId: a, now: 1000 });
  assert.equal(s.auction.square, 1);
  assert.equal(s.auction.min, 30);
  assert.match(reduce(s, { type: 'bid', playerId: b, amount: 20, now: 1100 }).error, /mínima/);
  s = apply(s, { type: 'bid', playerId: b, amount: 30, now: 1100 });
  s = apply(s, { type: 'bid', playerId: c, amount: 45, now: 1200 });
  assert.match(reduce(s, { type: 'closeAuction', playerId: b, now: 2000 }).error, /sigue abierta/);
  s = apply(s, { type: 'closeAuction', playerId: b, now: s.auction.endsAt });
  assert.equal(s.props[1].owner, c);
  assert.equal(s.auction.square, 39);
  s = apply(s, { type: 'closeAuction', playerId: b, now: s.auction.endsAt });
  assert.equal(s.props[39], undefined);
  assert.equal(s.auction, null);
});

test('fin de turno automático después de 5 segundos', () => {
  let s = newGame(2);
  s.phase = 'end';
  s.phaseAt = 10000;
  const other = s.players[1].id;
  assert.ok(reduce(s, { type: 'autoEnd', playerId: other, now: 12000 }).error);
  s = apply(s, { type: 'autoEnd', playerId: other, now: 15000 });
  assert.equal(s.turn, 1);
});

test('ronda obligatoria: sin zonas y banco vacío hay que proponer antes de tirar', () => {
  let s = newGame(2);
  const [a, b] = s.players.map((p) => p.id);
  let k = 0;
  SQUARES.forEach((sq, i) => {
    if (['property', 'port', 'utility'].includes(sq.type)) s.props[i] = { owner: k++ % 2 ? a : b, houses: 0, mortgaged: false };
  });
  assert.match(reduce(s, { type: 'roll', playerId: a }).error, /Ronda de negocios/);
  s = apply(s, { type: 'proposeTrade', playerId: a, to: b, give: { money: 10, props: [] }, get: { money: 0, props: [1] } });
  assert.ok(!reduce(s, { type: 'roll', playerId: a }).error);
});

test('partidas aleatorias completas sin errores', () => {
  for (let g = 0; g < 30; g++) {
    let s = newGame(2 + (g % 5));
    for (let step = 0; step < 5000 && s.status === 'playing'; step++) {
      const p = s.players[s.turn];
      const act = (type, extra = {}) => reduce(s, { type, playerId: p.id, ...extra });
      let r;
      if (s.auction) {
        const bidder = s.players.find((x) => !x.bankrupt && x.id !== s.auction.seller && x.money > s.auction.min + 100);
        if (bidder && !s.auction.bidder) {
          s = apply(s, { type: 'bid', playerId: bidder.id, amount: s.auction.min, now: s.auction.endsAt - 1000 });
        }
        if (s.auction) s = apply(s, { type: 'closeAuction', playerId: p.id, now: s.auction.endsAt });
        continue;
      }
      if (s.trade) s = apply(s, { type: 'rejectTrade', playerId: s.trade.to });
      if (mustTradeNow(s, p)) {
        const other = s.players.find((x) => x.id !== p.id && !x.bankrupt);
        const theirs = Object.keys(s.props).map(Number).find((i) => s.props[i].owner === other.id);
        const mine = Object.keys(s.props).map(Number).filter((i) => s.props[i].owner === p.id);
        const give = p.money > 0 ? { money: 1, props: [] } : { money: 0, props: [mine[0]] };
        const t = reduce(s, { type: 'proposeTrade', playerId: p.id, to: other.id, give, get: { money: 0, props: [theirs] } });
        if (!t.error) {
          s = apply(t.state, { type: 'rejectTrade', playerId: other.id });
          continue;
        }
        s.turnProposed = true; // casas en la zona: no se puede proponer, se salta
      }
      if (p.money < 0) {
        const mine = Object.keys(s.props).filter((i) => s.props[i].owner === p.id).map(Number);
        r = null;
        for (const i of mine) {
          r = act(s.props[i].houses > 0 ? 'sellHouse' : 'mortgage', { square: i });
          if (!r.error) break;
        }
        if (!r || r.error) r = act('bankrupt');
      } else if (s.phase === 'roll') r = act('roll');
      else if (s.phase === 'buy') r = act(Math.random() < 0.8 ? 'buy' : 'pass');
      else {
        const mine = Object.keys(s.props).filter((i) => s.props[i].owner === p.id).map(Number);
        const target = mine[Math.floor(Math.random() * Math.max(1, mine.length))];
        if (target !== undefined && SQUARES[target].type === 'property' && p.money > 600) {
          const b = act('build', { square: target });
          if (!b.error) s = b.state;
        }
        r = reduce(s, { type: 'endTurn', playerId: p.id });
      }
      if (r.error && r.error.includes('No te alcanza')) r = act('pass');
      assert.ok(!r.error, r.error);
      s = r.state;
      for (const pl of s.players) assert.ok(Number.isFinite(pl.money));
    }
  }
});

test('subasta: si todos pasan se cierra al tiro', () => {
  let s = newGame(3);
  const [a, b, c] = s.players.map((p) => p.id);
  s.props[1] = { owner: a, houses: 0, mortgaged: false };
  s = apply(s, { type: 'bankrupt', playerId: a, now: 1000 });
  s = apply(s, { type: 'bid', playerId: b, amount: 30, now: 1100 });
  assert.match(reduce(s, { type: 'auctionPass', playerId: b, now: 1150 }).error, /ganando/);
  s = apply(s, { type: 'auctionPass', playerId: c, now: 1200 });
  assert.equal(s.props[1].owner, b);
  assert.equal(s.auction, null);
});

test('hipoteca: a la tercera vuelta se remata y el dueño recibe 50%', () => {
  let s = newGame(3);
  const [a, b, c] = s.players.map((p) => p.id);
  s.props[1] = { owner: a, houses: 0, mortgaged: false };
  s = apply(s, { type: 'mortgage', playerId: a, square: 1, now: 1 });
  assert.equal(s.props[1].laps, 0);
  s.props[1].laps = 2;
  s.players[0].pos = 39;
  const before = s.players[0].money;
  s = apply(s, { type: 'roll', playerId: a, now: 2000 });
  assert.ok(!s.props[1]);
  assert.equal(s.auction.square, 1);
  assert.equal(s.auction.seller, a);
  assert.match(reduce(s, { type: 'bid', playerId: a, amount: 30, now: 2100 }).error, /propia/);
  s = apply(s, { type: 'bid', playerId: b, amount: 100, now: 2100 });
  s = apply(s, { type: 'auctionPass', playerId: c, now: 2200 });
  assert.equal(s.props[1].owner, b);
  const pa = s.players.find((p) => p.id === a);
  assert.ok(pa.money >= before + 50, 'el dueño recibe la mitad del remate');
});

test('la jugada guarda el recorrido y el arriendo pagado', () => {
  let s = newGame(2);
  const [a, b] = s.players.map((p) => p.id);
  for (let i = 1; i < 39; i++) if (SQUARES[i].price) s.props[i] = { owner: b, houses: 0, mortgaged: false };
  s.players[0].pos = 0;
  s = apply(s, { type: 'roll', playerId: a, now: 1000 });
  const pa = s.players.find((p) => p.id === a);
  assert.equal(s.path.player, a);
  assert.equal(s.path.start, 0);
  assert.equal(s.path.stops[s.path.stops.length - 1].pos, pa.pos);
  if (s.props[pa.pos] && !s.lastCard) {
    assert.equal(s.lastRent.payerId, a);
    assert.ok(s.lastRent.amount > 0);
  }
});

test('el fin automático espera a que termine la animación de la tarjeta', () => {
  let s = newGame(2);
  const a = s.players[0].id;
  s.status = 'playing';
  s.phase = 'end';
  s.phaseAt = 1000;
  s.path = { id: s.rollId, player: a, start: 4, stops: [{ pos: 7, card: true }, { pos: 24 }], at: 1000 };
  const ms = pathMs(s.path);
  assert.ok(ms > 2600 + 17 * 100, 'incluye la pausa de la tarjeta y el viaje');
  assert.match(reduce(s, { type: 'autoEnd', playerId: a, now: 1000 + 5000 }).error, /Todavía/);
  assert.ok(reduce(s, { type: 'autoEnd', playerId: a, now: 1000 + ms + 5000 }).state);
});
