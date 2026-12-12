import { SQUARES, GROUPS, fmt } from '../game/board.js';

// Posición en la grilla 11x11: la Salida está abajo a la derecha y se avanza en sentido horario.
export function gridPos(i) {
  if (i <= 10) return { row: 11, col: 11 - i };
  if (i <= 20) return { row: 11 - (i - 10), col: 1 };
  if (i <= 30) return { row: 1, col: 1 + (i - 20) };
  return { row: 1 + (i - 30), col: 11 };
}

function side(i) {
  if (i % 10 === 0) return 'corner';
  if (i < 10) return 'bottom';
  if (i < 20) return 'left';
  if (i < 30) return 'top';
  return 'right';
}

const ICONS = {
  start: '➡️',
  jail: '🚔',
  free: '🏖️',
  gotojail: '👮',
  tax: '🧾',
  port: '⚓',
};

function Square({ i, state, onClick }) {
  const sq = SQUARES[i];
  const pr = state.props[i];
  const owner = pr && state.players.find((p) => p.id === pr.owner);
  const here = state.players.filter((p) => !p.bankrupt && p.pos === i);
  const { row, col } = gridPos(i);
  const s = side(i);
  const icon = sq.type === 'card' ? (sq.deck === 'fortuna' ? '❓' : '⭐') : sq.icon || ICONS[sq.type];

  return (
    <button
      className={`sq ${s} t-${sq.type} ${state.lastLanded === i ? 'landed' : ''} ${pr && pr.mortgaged ? 'mortgaged' : ''}`}
      style={{ gridRow: row, gridColumn: col }}
      onClick={() => onClick(i)}
      title={sq.name}
    >
      {sq.type === 'property' && (
        <div className="band" style={{ background: GROUPS[sq.group].color }}>
          {pr && pr.houses > 0 && (
            <span className="houses">{pr.houses === 5 ? '🏢' : '🏠'.repeat(pr.houses)}</span>
          )}
        </div>
      )}
      <div className="sq-body">
        {icon && <div className="sq-icon">{icon}</div>}
        <div className="sq-name">{sq.name}</div>
        {sq.price && !pr && <div className="sq-price">{fmt(sq.price)}</div>}
        {sq.type === 'tax' && <div className="sq-price">{fmt(sq.amount)}</div>}
      </div>
      {owner && <div className="owner-bar" style={{ background: owner.color }} />}
      {here.length > 0 && (
        <div className="tokens">
          {here.map((p) => (
            <span
              key={p.id}
              className={`token small ${state.players[state.turn] && state.players[state.turn].id === p.id ? 'active' : ''}`}
              style={{ background: p.color }}
              title={p.name}
            >
              {p.token}
            </span>
          ))}
        </div>
      )}
      {i === 10 && state.players.some((p) => p.inJail && !p.bankrupt) && <div className="bars" />}
    </button>
  );
}

const DIE = ['', '⚀', '⚁', '⚂', '⚃', '⚄', '⚅'];

export default function Board({ state, onSquare }) {
  const cur = state.players[state.turn];
  const lastEvent = [...state.log].reverse().find((l) => l.k !== 'chat' && l.k !== 'turn');
  return (
    <div className="board-wrap">
      <div className="board">
        {SQUARES.map((_, i) => (
          <Square key={i} i={i} state={state} onClick={onSquare} />
        ))}
        <div className="center">
          <div className="center-title">
            <span>🗿</span> Fundo Chile
          </div>
          {state.dice && (
            <div className="dice" key={state.rollId}>
              <span>{DIE[state.dice[0]]}</span>
              <span>{DIE[state.dice[1]]}</span>
            </div>
          )}
          {state.status === 'playing' && cur && (
            <div className="center-turn">
              Turno de <b style={{ color: cur.color }}>{cur.token} {cur.name}</b>
            </div>
          )}
          {state.lastCard && state.lastCard.rollId === state.rollId && (
            <div className={`card-pop ${state.lastCard.deck}`}>
              <div className="card-title">{state.lastCard.deck === 'fortuna' ? '❓ Fortuna' : '⭐ Cosas de Chile'}</div>
              {state.lastCard.text}
            </div>
          )}
          {lastEvent && !(state.lastCard && state.lastCard.rollId === state.rollId) && (
            <div className="center-event">{lastEvent.m}</div>
          )}
        </div>
      </div>
    </div>
  );
}
