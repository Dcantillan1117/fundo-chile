import { useEffect, useRef, useState } from 'react';
import { SQUARES, GROUPS, JAIL_FINE, fmt } from '../game/board.js';
import Board from './Board.jsx';
import SquareModal from './SquareModal.jsx';
import TradeModal from './TradeModal.jsx';

function offerText(state, offer) {
  const parts = offer.props.map((i) => SQUARES[i].name);
  if (offer.money) parts.push(fmt(offer.money));
  return parts.length ? parts.join(', ') : 'nada';
}

function TurnPanel({ state, me, act }) {
  const cur = state.players[state.turn];
  const myTurn = cur && cur.id === me.id && state.status === 'playing';

  if (state.status === 'ended') {
    const w = state.players.find((p) => p.id === state.winner);
    return (
      <div className="panel-box winner">
        🏆 <b>{w ? w.name : '¿?'}</b> ganó la partida.
      </div>
    );
  }
  if (me.bankrupt) {
    return <div className="panel-box">💸 Quedaste en quiebra. Puedes seguir mirando la partida.</div>;
  }

  return (
    <div className={`panel-box turn ${myTurn ? 'mine' : ''}`}>
      <div className="turn-head">
        {myTurn ? (
          <b>¡Es tu turno!</b>
        ) : (
          <span>
            Esperando a <b style={{ color: cur.color }}>{cur.token} {cur.name}</b>
            {state.phase === 'buy' && state.pending && <> (decide si compra {SQUARES[state.pending.square].name})</>}
          </span>
        )}
      </div>

      {me.money < 0 && (
        <div className="debt">
          Debes {fmt(-me.money)}. Hipoteca propiedades o vende casas (toca tus propiedades), o declárate en quiebra.
        </div>
      )}

      {myTurn && state.phase === 'roll' && (
        <div className="actions">
          {me.inJail && (
            <>
              <p className="muted">Estás en el calabozo (intento {me.jailTurns + 1} de 3).</p>
              <button className="btn" onClick={() => act('payJail')}>Pagar fianza {fmt(JAIL_FINE)}</button>
              {me.jailCards.length > 0 && (
                <button className="btn" onClick={() => act('useJailCard')}>Usar tarjeta para salir</button>
              )}
            </>
          )}
          <button className="btn primary big" onClick={() => act('roll')}>
            🎲 {me.inJail ? 'Tirar buscando dobles' : state.doubles > 0 ? 'Tirar otra vez (dobles)' : 'Tirar dados'}
          </button>
        </div>
      )}

      {myTurn && state.phase === 'buy' && state.pending && (
        <BuyBox state={state} me={me} act={act} />
      )}

      {myTurn && state.phase === 'end' && (
        <div className="actions">
          <button className="btn primary big" onClick={() => act('endTurn')}>Terminar turno ➡️</button>
        </div>
      )}
    </div>
  );
}

function BuyBox({ state, me, act }) {
  const sq = SQUARES[state.pending.square];
  const color = sq.type === 'property' ? GROUPS[sq.group].color : '#555';
  return (
    <div className="buy-box">
      <div className="buy-title" style={{ background: color }}>{sq.name}</div>
      <p>
        Está a la venta por <b>{fmt(sq.price)}</b>. Tienes {fmt(me.money)}.
      </p>
      <div className="actions row">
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
      <b>🤝 {from.name}</b> ofrece a <b>{to.name}</b>:
      <div className="trade-lines">
        <div>Entrega: {offerText(state, t.give)}</div>
        <div>Pide: {offerText(state, t.get)}</div>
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

function Players({ state, me, act, onSquare }) {
  const isHost = state.hostId === me.id;
  return (
    <div className="panel-box players">
      {state.players.map((p, idx) => {
        const owned = Object.entries(state.props)
          .filter(([, pr]) => pr.owner === p.id)
          .map(([i]) => Number(i))
          .sort((a, b) => a - b);
        return (
          <div key={p.id} className={`player ${p.bankrupt ? 'out' : ''} ${idx === state.turn ? 'current' : ''}`}>
            <div className="player-row">
              <span className="token" style={{ background: p.color }}>{p.token}</span>
              <span className="pname">
                {p.name}
                {p.id === me.id && <span className="tag me">tú</span>}
                {p.inJail && ' 🚔'}
                {p.jailCards.length > 0 && ' 🎟️'}
              </span>
              <span className={`money ${p.money < 0 ? 'neg' : ''}`}>{p.bankrupt ? 'quiebra' : fmt(p.money)}</span>
              {isHost && p.id !== me.id && !p.bankrupt && state.status === 'playing' && (
                <button
                  className="btn tiny ghost"
                  title="Sacar del juego"
                  onClick={() => confirm(`¿Sacar a ${p.name} de la partida? Sus propiedades vuelven al banco.`) && act('bankrupt', { target: p.id })}
                >
                  ✕
                </button>
              )}
            </div>
            {owned.length > 0 && (
              <div className="chips">
                {owned.map((i) => {
                  const sq = SQUARES[i];
                  const pr = state.props[i];
                  const bg = sq.type === 'property' ? GROUPS[sq.group].color : '#4b5563';
                  return (
                    <button
                      key={i}
                      className={`chip ${pr.mortgaged ? 'mortgaged' : ''}`}
                      style={{ background: bg }}
                      onClick={() => onSquare(i)}
                      title={sq.name}
                    >
                      {sq.name}
                      {pr.houses > 0 && ` ${pr.houses === 5 ? '🏢' : '🏠' + pr.houses}`}
                    </button>
                  );
                })}
              </div>
            )}
          </div>
        );
      })}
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

export default function Game({ state, me, act, onExit }) {
  const [selected, setSelected] = useState(null);
  const [trading, setTrading] = useState(false);
  const playing = state.status === 'playing' && !me.bankrupt;

  return (
    <div className="game">
      <Board state={state} onSquare={setSelected} />
      <aside className="panel">
        <div className="panel-top">
          <span className="room-pill">Sala {state.code}</span>
          <span className="my-money">
            {me.token} {fmt(me.money)}
          </span>
        </div>
        <TurnPanel state={state} me={me} act={act} />
        <TradeBanner state={state} me={me} act={act} />
        <Players state={state} me={me} act={act} onSquare={setSelected} />
        {playing && (
          <div className="actions row">
            <button className="btn" disabled={!!state.trade} onClick={() => setTrading(true)}>🤝 Proponer intercambio</button>
            <button
              className="btn ghost danger"
              onClick={() => confirm('¿Seguro que te declaras en quiebra? Quedarás fuera de la partida.') && act('bankrupt')}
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
      {selected !== null && (
        <SquareModal state={state} me={me} i={selected} act={act} onClose={() => setSelected(null)} />
      )}
      {trading && <TradeModal state={state} me={me} act={act} onClose={() => setTrading(false)} />}
    </div>
  );
}
