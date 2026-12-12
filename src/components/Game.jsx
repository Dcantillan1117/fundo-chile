import { useEffect, useRef, useState } from 'react';
import { SQUARES, GROUPS, JAIL_FINE, JAIL_POS, AUTO_END_MS, STEP_MS, CARD_HOLD_MS, JUMP_MS, fmt } from '../game/board.js';
import { mustTradeNow, propsOf, autoEndFrom } from '../game/engine.js';
import Board from './Board.jsx';
import Pawn from './Pawn.jsx';
import DeedCard from './DeedCard.jsx';
import Auction from './Auction.jsx';
import SquareModal from './SquareModal.jsx';
import TradeModal from './TradeModal.jsx';


// Posición que se dibuja de cada ficha. Sigue el recorrido de la jugada (state.path):
// avanza casilla por casilla hasta cada parada, se detiene a leer la tarjeta y luego viaja.
function useStepper(players, path) {
  const [disp, setDisp] = useState(() => Object.fromEntries(players.map((p) => [p.id, p.pos])));
  const ref = useRef({ players, path });
  ref.current = { players, path };
  // Recorridos ya vistos al cargar: no se repiten.
  const routes = useRef(Object.fromEntries(players.map((p) => [p.id, { pathId: path && path.id, queue: [], until: 0 }])));
  useEffect(() => {
    const id = setInterval(() => {
      const t = Date.now();
      setDisp((prev) => {
        let changed = false;
        const next = { ...prev };
        const { players: ps, path: pa } = ref.current;
        for (const p of ps) {
          const cur = prev[p.id];
          let r = routes.current[p.id];
          if (!r) r = routes.current[p.id] = { pathId: pa && pa.id, queue: [], until: 0 };
          if (pa && pa.player === p.id && pa.id !== r.pathId) {
            r.pathId = pa.id;
            r.queue = pa.stops.map((x) => ({ ...x }));
            r.until = 0;
          }
          if (cur === undefined || p.bankrupt) {
            if (cur !== p.pos) {
              next[p.id] = p.pos;
              changed = true;
            }
            r.queue = [];
            continue;
          }
          if (t < r.until) continue;
          const stop = r.queue[0];
          const target = stop ? stop.pos : p.pos;
          if (cur === target) {
            if (stop) {
              r.queue.shift();
              if (stop.card && r.queue.length) r.until = t + CARD_HOLD_MS;
            }
            continue;
          }
          changed = true;
          const jump = stop ? stop.jump : p.inJail && p.pos === JAIL_POS;
          if (jump) {
            if (!r.jumpAt) {
              r.jumpAt = t + JUMP_MS;
              changed = false;
            } else if (t >= r.jumpAt) {
              r.jumpAt = 0;
              next[p.id] = target;
            } else changed = false;
            continue;
          }
          const fwd = (target - cur + 40) % 40;
          if (fwd >= 37) next[p.id] = (cur + 39) % 40; // retrocede
          else next[p.id] = (cur + (fwd > 12 ? 2 : 1)) % 40;
          if (fwd === 1 || (fwd > 12 && fwd === 2)) next[p.id] = target;
        }
        return changed ? next : prev;
      });
    }, STEP_MS);
    return () => clearInterval(id);
  }, []);
  const moving = players.some((p) => !p.bankrupt && disp[p.id] !== undefined && disp[p.id] !== p.pos);
  return [disp, moving];
}

function useClock(now, ms = 250) {
  const [t, setT] = useState(now());
  useEffect(() => {
    const id = setInterval(() => setT(now()), ms);
    return () => clearInterval(id);
  }, [now, ms]);
  return t;
}

function offerText(offer) {
  const parts = offer.props.map((i) => SQUARES[i].name);
  if (offer.money) parts.push(fmt(offer.money));
  return parts.join(', ');
}

function TurnPanel({ state, me, act, moving, autoLeft, onTrade }) {
  const cur = state.players[state.turn];
  const myTurn = cur && cur.id === me.id && state.status === 'playing';

  if (state.status === 'ended') {
    const w = state.players.find((p) => p.id === state.winner);
    return (
      <div className="panel-box winner">
        🏆 <b>{w ? w.name : '¿?'}</b> ganó la partida y se quedó con el fundo.
      </div>
    );
  }
  if (me.bankrupt) {
    return <div className="panel-box">💸 Quedaste en quiebra. Puedes seguir mirando la partida.</div>;
  }

  const forced = myTurn && mustTradeNow(state, me);

  return (
    <div className={`panel-box turn ${myTurn ? 'mine' : ''}`}>
      <div className="turn-head">
        <Pawn token={cur.token} color={cur.color} size={34} active />
        {myTurn ? (
          <b>¡Es tu turno!</b>
        ) : (
          <span>
            Turno de <b style={{ color: cur.color }}>{cur.name}</b>
            {state.phase === 'buy' && state.pending && !moving && <> · decide si compra {SQUARES[state.pending.square].name}</>}
          </span>
        )}
      </div>

      {me.money < 0 && (
        <div className="debt">
          Debes {fmt(-me.money)}. Hipoteca propiedades o vende casas (toca tus tarjetas), o declárate en quiebra.
        </div>
      )}

      {state.auction && <p className="muted">⏸️ El juego sigue cuando termine la subasta.</p>}

      {moving && <p className="muted moving">La ficha va avanzando…</p>}

      {myTurn && !moving && !state.auction && state.phase === 'roll' && (
        <div className="actions">
          {forced && (
            <div className="forced">
              <b>🤝 Ronda de negocios</b>
              <span>El banco no tiene más propiedades y no tienes ninguna zona completa: propón un intercambio antes de tirar.</span>
              <button className="btn primary" onClick={onTrade}>Proponer intercambio</button>
            </div>
          )}
          {me.inJail && (
            <>
              <p className="muted">Estás en el calabozo (intento {me.jailTurns + 1} de 3).</p>
              <button className="btn" disabled={forced} onClick={() => act('payJail')}>Pagar fianza {fmt(JAIL_FINE)}</button>
              {me.jailCards.length > 0 && (
                <button className="btn" disabled={forced} onClick={() => act('useJailCard')}>Usar tarjeta para salir</button>
              )}
            </>
          )}
          {!forced && <p className="muted">🎲 Tira los dados desde el centro del tablero.</p>}
        </div>
      )}

      {myTurn && !moving && state.phase === 'buy' && state.pending && <BuyBox state={state} me={me} act={act} />}

      {!moving && autoLeft !== null && (
        <div className="auto-end">
          <div className="timer-bar">
            <span style={{ width: `${(autoLeft / AUTO_END_MS) * 100}%` }} />
          </div>
          <small>El turno termina solo en {Math.ceil(autoLeft / 1000)} s</small>
        </div>
      )}
    </div>
  );
}

function BuyBox({ state, me, act }) {
  const i = state.pending.square;
  const sq = SQUARES[i];
  return (
    <div className="buy-box">
      <DeedCard i={i} pr={null} className="big" />
      <div className="buy-side">
        <p>
          Está a la venta por <b>{fmt(sq.price)}</b>.
          <br />
          Tienes {fmt(me.money)}.
        </p>
        <button className="btn primary" disabled={me.money < sq.price} onClick={() => act('buy')}>
          Comprar
        </button>
        <button className="btn" onClick={() => act('pass')}>No comprar</button>
      </div>
    </div>
  );
}

function TradeBanner({ state, me, act }) {
  const t = state.trade;
  if (!t) return null;
  const from = state.players.find((p) => p.id === t.from);
  const to = state.players.find((p) => p.id === t.to);
  return (
    <div className="panel-box trade-banner">
      <b>🤝 {from.name}</b> le ofrece a <b>{to.name}</b>:
      <div className="trade-lines">
        <div>
          <span className="tl">Entrega</span> {offerText(t.give)}
        </div>
        <div>
          <span className="tl">Pide</span> {offerText(t.get)}
        </div>
      </div>
      {me.id === t.to && (
        <div className="actions row">
          <button className="btn primary" onClick={() => act('acceptTrade')}>Aceptar</button>
          <button className="btn" onClick={() => act('rejectTrade')}>Rechazar</button>
        </div>
      )}
      {me.id === t.from && (
        <button className="btn ghost" onClick={() => act('rejectTrade')}>Retirar oferta</button>
      )}
    </div>
  );
}

function Players({ state, me, act, onCards }) {
  const isHost = state.hostId === me.id;
  return (
    <div className="panel-box players">
      {state.players.map((p, idx) => {
        const owned = propsOf(state, p.id);
        return (
          <div key={p.id} className={`player ${p.bankrupt ? 'out' : ''} ${idx === state.turn ? 'current' : ''}`}>
            <Pawn token={p.token} color={p.color} size={36} />
            <div className="pinfo">
              <span className="pname">
                {p.name}
                {p.id === me.id && <span className="tag me">tú</span>}
                {p.inJail && ' 🚔'}
                {p.jailCards.length > 0 && ' 🎟️'}
              </span>
              <span className={`money ${p.money < 0 ? 'neg' : ''}`}>{p.bankrupt ? 'En quiebra' : fmt(p.money)}</span>
            </div>
            {owned.length > 0 && (
              <button className="cards-btn" onClick={() => onCards(p.id)} title="Ver sus tarjetas">
                <span className="mini-stack">
                  {owned.slice(0, 3).map((i) => (
                    <span key={i} style={{ background: SQUARES[i].type === 'property' ? GROUPS[SQUARES[i].group].color : '#334155' }} />
                  ))}
                </span>
                {owned.length}
              </button>
            )}
            {isHost && p.id !== me.id && !p.bankrupt && state.status === 'playing' && (
              <button
                className="btn tiny ghost"
                title="Sacar del juego"
                onClick={() =>
                  confirm(`¿Sacar a ${p.name} de la partida? Sus propiedades se subastan.`) && act('bankrupt', { target: p.id })
                }
              >
                ✕
              </button>
            )}
          </div>
        );
      })}
    </div>
  );
}

function Hand({ state, me, onSquare }) {
  const owned = propsOf(state, me.id);
  if (!owned.length) return null;
  return (
    <div className="panel-box hand-box">
      <div className="box-title">Tus propiedades ({owned.length})</div>
      <div className="hand">
        {owned.map((i) => (
          <DeedCard key={i} i={i} pr={state.props[i]} onClick={() => onSquare(i)} />
        ))}
      </div>
    </div>
  );
}

function CardsModal({ state, playerId, onSquare, onClose }) {
  const p = state.players.find((x) => x.id === playerId);
  const owned = propsOf(state, playerId);
  return (
    <div className="modal-bg" onClick={onClose}>
      <div className="modal cards-modal" onClick={(e) => e.stopPropagation()}>
        <h3>
          <Pawn token={p.token} color={p.color} size={30} /> Propiedades de {p.name}
        </h3>
        <div className="cards-grid">
          {owned.map((i) => (
            <DeedCard key={i} i={i} pr={state.props[i]} onClick={() => onSquare(i)} />
          ))}
        </div>
        <button className="btn ghost close" onClick={onClose}>Cerrar</button>
      </div>
    </div>
  );
}

function Log({ state, act }) {
  const [text, setText] = useState('');
  const ref = useRef(null);
  useEffect(() => {
    if (ref.current) ref.current.scrollTop = ref.current.scrollHeight;
  }, [state.log.length]);
  const send = (e) => {
    e.preventDefault();
    if (!text.trim()) return;
    act('chat', { text });
    setText('');
  };
  return (
    <div className="panel-box log">
      <div className="log-list" ref={ref}>
        {state.log.map((l, i) => (
          <div key={i} className={`log-line ${l.k || ''}`}>
            {l.k === 'chat' ? (
              <>
                <b style={{ color: l.color }}>{l.by}:</b> {l.m}
              </>
            ) : (
              l.m
            )}
          </div>
        ))}
      </div>
      <form className="chat" onSubmit={send}>
        <input value={text} maxLength={200} placeholder="Escribe al chat…" onChange={(e) => setText(e.target.value)} />
        <button className="btn">Enviar</button>
      </form>
    </div>
  );
}

// Botones de tirar y terminar turno, en el centro del tablero bajo los mazos.
function CenterControls({ state, me, act, moving, autoLeft }) {
  const cur = state.players[state.turn];
  if (state.status !== 'playing' || !cur || cur.id !== me.id || me.bankrupt) return null;
  if (moving || state.auction) return null;
  if (state.phase === 'roll') {
    const forced = mustTradeNow(state, me);
    return (
      <button className="btn primary center-btn" disabled={forced} onClick={() => act('roll')}>
        🎲 {forced ? 'Primero propón un intercambio' : me.inJail ? 'Tirar buscando dobles' : state.doubles > 0 ? 'Tirar otra vez' : 'Tirar dados'}
      </button>
    );
  }
  if (state.phase === 'end') {
    return (
      <button className="btn primary center-btn end" disabled={me.money < 0} onClick={() => act('endTurn')}>
        Terminar turno ➡️{autoLeft !== null && <small> {Math.ceil(autoLeft / 1000)}</small>}
      </button>
    );
  }
  return null;
}

export default function Game({ state, me, act, onExit, now }) {
  const [selected, setSelected] = useState(null);
  const [trading, setTrading] = useState(false);
  const [cardsOf, setCardsOf] = useState(null);
  const [view3d, setView3d] = useState(() => localStorage.getItem('fc:3d') !== '0');
  const [disp, moving] = useStepper(state.players, state.path);
  const clock = useClock(now);
  const playing = state.status === 'playing' && !me.bankrupt;
  const cur = state.players[state.turn];

  // Hora (del servidor) en que la ficha terminó de moverse: el fin automático cuenta desde ahí.
  const stoppedAt = useRef(0);
  useEffect(() => {
    if (!moving) stoppedAt.current = now();
  }, [moving, now]);

  // Fin de turno automático: 5 s sin hacer nada después de lanzar.
  const autoCan = state.status === 'playing' && state.phase === 'end' && !state.auction && cur && cur.money >= 0;
  const autoAt = autoCan ? Math.max(autoEndFrom(state) + AUTO_END_MS, stoppedAt.current + AUTO_END_MS) : null;
  const autoLeft = autoAt !== null && !moving ? Math.max(0, autoAt - clock) : null;
  useEffect(() => {
    if (autoLeft === 0) act('autoEnd', {}, { silent: true });
  }, [autoLeft === 0, state.rev]); // eslint-disable-line react-hooks/exhaustive-deps

  // Cierre de subasta cuando se acaba el tiempo (lo pide cualquier navegador).
  const auctionOver = state.auction && clock >= state.auction.endsAt;
  useEffect(() => {
    if (auctionOver) act('closeAuction', {}, { silent: true });
  }, [auctionOver, state.rev]); // eslint-disable-line react-hooks/exhaustive-deps

  const toggle3d = () => {
    localStorage.setItem('fc:3d', view3d ? '0' : '1');
    setView3d(!view3d);
  };

  return (
    <div className="game-shell">
      <header className="topbar">
        <div className="brand">🗿 Fundo <span>Chile</span></div>
        <span className="room-pill">Sala {state.code}</span>
        <button className="btn view-btn" onClick={toggle3d}>{view3d ? '🗺️ Vista 2D' : '🧊 Vista 3D'}</button>
        <span className="my-money">
          <Pawn token={me.token} color={me.color} size={30} /> {fmt(me.money)}
        </span>
      </header>
      <div className="game">
        <main className="board-col">
          <Board
            state={state}
            onSquare={setSelected}
            disp={disp}
            moving={moving}
            view3d={view3d}
            controls={<CenterControls state={state} me={me} act={act} moving={moving} autoLeft={autoLeft} />}
          />
          {state.auction && <Auction state={state} me={me} act={act} now={clock} />}
        </main>
        <aside className="panel">
          <TurnPanel state={state} me={me} act={act} moving={moving} autoLeft={autoLeft} onTrade={() => setTrading(true)} />
          <TradeBanner state={state} me={me} act={act} />
          <Players state={state} me={me} act={act} onCards={setCardsOf} />
          <Hand state={state} me={me} onSquare={setSelected} />
          {playing && (
            <div className="actions row">
              <button className="btn" disabled={!!state.trade} onClick={() => setTrading(true)}>🤝 Proponer intercambio</button>
              <button
                className="btn ghost danger"
                onClick={() => confirm('¿Seguro que te declaras en quiebra? Quedarás fuera y tus propiedades se subastan.') && act('bankrupt')}
              >
                Rendirse
              </button>
            </div>
          )}
          {state.status === 'ended' && (
            <button className="btn" onClick={onExit}>Volver al inicio</button>
          )}
          <Log state={state} act={act} />
        </aside>
      </div>
      {selected !== null && (
        <SquareModal state={state} me={me} i={selected} act={act} onClose={() => setSelected(null)} />
      )}
      {cardsOf && (
        <CardsModal
          state={state}
          playerId={cardsOf}
          onSquare={(i) => {
            setCardsOf(null);
            setSelected(i);
          }}
          onClose={() => setCardsOf(null)}
        />
      )}
      {trading && (
        <TradeModal state={state} me={me} act={act} forced={mustTradeNow(state, me)} onClose={() => setTrading(false)} />
      )}
    </div>
  );
}
