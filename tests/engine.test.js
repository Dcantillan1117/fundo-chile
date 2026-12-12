import { test } from 'node:test';
import assert from 'node:assert/strict';
import { reduce } from '../src/game/engine.js';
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

test('partidas aleatorias completas sin errores', () => {
  for (let g = 0; g < 30; g++) {
    let s = newGame(2 + (g % 5));
    for (let step = 0; step < 4000 && s.status === 'playing'; step++) {
      const p = s.players[s.turn];
      const act = (type, extra = {}) => reduce(s, { type, playerId: p.id, ...extra });
      let r;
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
