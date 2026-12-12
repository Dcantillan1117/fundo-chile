import { useEffect, useState } from 'react';
import { SQUARES, GROUPS, fmt } from '../game/board.js';
import Pawn from './Pawn.jsx';
import Dice from './Dice.jsx';

// Grilla 11x11: esquinas más grandes (1.55) y 9 casillas normales por lado.
const CORNER = 1.55;
const TOTAL = CORNER * 2 + 9;

export function gridPos(i) {
  if (i <= 10) return { row: 11, col: 11 - i };
  if (i <= 20) return { row: 11 - (i - 10), col: 1 };
  if (i <= 30) return { row: 1, col: 1 + (i - 20) };
  return { row: 1 + (i - 30), col: 11 };
}

function axisCenter(n) {
  if (n === 1) return CORNER / 2;
  if (n === 11) return TOTAL - CORNER / 2;
  return CORNER + (n - 2) + 0.5;
}

// Centro de una casilla, en % del tablero.
function cellCenter(i) {
  const { row, col } = gridPos(i);
  return { x: (axisCenter(col) / TOTAL) * 100, y: (axisCenter(row) / TOTAL) * 100 };
}

function side(i) {
  if (i % 10 === 0) return 'corner';
  if (i < 10) return 'bottom';
  if (i < 20) return 'left';
  if (i < 30) return 'top';
  return 'right';
}

// Hacia dónde queda el borde interior de cada lado (donde va la franja de color y las casas).
const INNER = { bottom: [0, -1], top: [0, 1], left: [1, 0], right: [-1, 0] };

const ICONS = { start: '🏁', jail: '🚔', free: '🏖️', gotojail: '👮', tax: '🧾', port: '⚓' };

function Square({ i, state, onClick }) {
  const sq = SQUARES[i];
  const pr = state.props[i];
  const owner = pr && state.players.find((p) => p.id === pr.owner);
  const { row, col } = gridPos(i);
  const s = side(i);
  const icon = sq.type === 'card' ? (sq.deck === 'fortuna' ? '❓' : '⭐') : sq.icon || ICONS[sq.type];
  const zone = sq.type === 'property' ? `z-${sq.group}` : '';

  return (
    <button
      className={`sq ${s} t-${sq.type} ${zone} ${state.lastLanded === i ? 'landed' : ''} ${pr && pr.mortgaged ? 'mortgaged' : ''}`}
      style={{ gridRow: row, gridColumn: col }}
      onClick={() => onClick(i)}
      title={sq.name}
    >
      {sq.type === 'property' && <div className="band" style={{ '--zone': GROUPS[sq.group].color }} />}
      <div className="sq-body">
        {icon && <div className="sq-icon">{icon}</div>}
        <div className="sq-name">{sq.name}</div>
        {sq.price && !pr && <div className="sq-price">{fmt(sq.price)}</div>}
        {sq.type === 'tax' && <div className="sq-price">{fmt(sq.amount)}</div>}
      </div>
      {owner && <div className="owner-flag" style={{ background: owner.color }} title={owner.name} />}
      {i === 10 && state.players.some((p) => p.inJail && !p.bankrupt) && <div className="bars" />}
    </button>
  );
}

function Buildings({ state }) {
  const out = [];
  for (const [k, pr] of Object.entries(state.props)) {
    const i = Number(k);
    if (!pr.houses || SQUARES[i].type !== 'property') continue;
    const c = cellCenter(i);
    const [dx, dy] = INNER[side(i)];
    const along = dx === 0 ? [1, 0] : [0, 1];
    const n = pr.houses === 5 ? 1 : pr.houses;
    for (let h = 0; h < n; h++) {
      const off = (h - (n - 1) / 2) * 1.55;
      out.push(
        <div
          key={`${i}-${h}`}
          className={`piece building ${pr.houses === 5 ? 'hotel' : 'house'}`}
          style={{ left: `${c.x + dx * 2.6 + along[0] * off}%`, top: `${c.y + dy * 2.6 + along[1] * off + 0.6}%` }}
        >
          <span className="b-roof" />
          <span className="b-wall" />
        </div>,
      );
    }
  }
  return out;
}

function Pawns({ state, disp }) {
  const groups = {};
  const live = state.players.filter((p) => !p.bankrupt);
  live.forEach((p) => {
    const pos = disp[p.id] ?? p.pos;
    (groups[pos] = groups[pos] || []).push(p);
  });
  const cur = state.players[state.turn];
  return live.map((p) => {
    const pos = disp[p.id] ?? p.pos;
    const group = groups[pos];
    const k = group.indexOf(p);
    const c = cellCenter(pos);
    const spread = group.length > 1 ? 1.6 : 0;
    const angle = (k / group.length) * Math.PI * 2;
    return (
      <div
        key={p.id}
        className="piece pawn-piece"
        style={{
          left: `${c.x + Math.cos(angle) * spread}%`,
          top: `${c.y + Math.sin(angle) * spread + 1.2}%`,
          zIndex: Math.round(c.y * 10) + k,
        }}
        title={p.name}
      >
        <Pawn token={p.token} color={p.color} size="4.4cqw" active={cur && cur.id === p.id && state.status === 'playing'} />
      </div>
    );
  });
}

function CardReveal({ card }) {
  return (
    <div className={`card-reveal from-${card.deck}`}>
      <div className="card-flip">
        <div className="card-face card-back">
          <span>{card.deck === 'fortuna' ? '❓' : '⭐'}</span>
        </div>
        <div className="card-face card-front">
          <div className="card-title">{card.deck === 'fortuna' ? '❓ Fortuna' : '⭐ Cosas de Chile'}</div>
          <p>{card.text}</p>
          <small>{card.player}</small>
        </div>
      </div>
    </div>
  );
}

export default function Board({ state, onSquare, disp = {}, moving = false, view3d = false }) {
  const cur = state.players[state.turn];
  const lastEvent = [...state.log].reverse().find((l) => l.k !== 'chat' && l.k !== 'turn');

  // La tarjeta se levanta cuando la ficha llega a la casilla de Fortuna / Cosas de Chile.
  const [revealed, setRevealed] = useState(null);
  const card = state.lastCard && state.lastCard.rollId === state.rollId ? state.lastCard : null;
  useEffect(() => {
    if (!card) {
      setRevealed(null);
      return;
    }
    if (revealed === state.rollId) return;
    const drawer = state.players.find((p) => p.id === card.playerId);
    const there = drawer && disp[drawer.id] === card.from;
    if (there || !moving) setRevealed(state.rollId);
  }, [card, disp, moving, revealed, state.rollId, state.players]);
  const showCard = card && revealed === state.rollId;

  return (
    <div className={`board-stage ${view3d ? 'is3d' : ''}`}>
      <div className="board">
        {SQUARES.map((_, i) => (
          <Square key={i} i={i} state={state} onClick={onSquare} />
        ))}
        <div className="center">
          <div className="center-title">
            Fundo <span>Chile</span>
          </div>
          <div className="decks">
            <div className={`deck fortuna ${showCard && card.deck === 'fortuna' ? 'drawn' : ''}`}>
              <span>❓</span>
              <b>Fortuna</b>
            </div>
            <div className="dice-slot">{state.dice && <Dice dice={state.dice} rollId={state.rollId} />}</div>
            <div className={`deck cosas ${showCard && card.deck === 'cosas' ? 'drawn' : ''}`}>
              <span>⭐</span>
              <b>Cosas de Chile</b>
            </div>
          </div>
          {state.status === 'playing' && cur && (
            <div className="center-turn">
              Turno de <b style={{ color: cur.color }}>{cur.name}</b>
            </div>
          )}
          {lastEvent && !showCard && <div className="center-event">{lastEvent.m}</div>}
        </div>
        <div className="piece-layer">
          <Buildings state={state} />
          <Pawns state={state} disp={disp} />
        </div>
        {showCard && <CardReveal key={state.rollId} card={card} />}
      </div>
    </div>
  );
}
