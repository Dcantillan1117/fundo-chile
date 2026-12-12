import { useState } from 'react';
import { MIN_PLAYERS, MAX_PLAYERS, TOKEN_LIST } from '../game/board.js';
import Pawn from './Pawn.jsx';

export default function Lobby({ state, me, mode, act, onExit }) {
  const [copied, setCopied] = useState(false);
  const isHost = state.hostId === me.id;
  const link = `${location.origin}${location.pathname}?sala=${state.code}`;
  const takenBy = Object.fromEntries(state.players.map((p) => [p.token, p]));

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(link);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      prompt('Copia este link:', link);
    }
  };

  const leave = async () => {
    await act('leave');
    onExit();
  };

  return (
    <div className="home">
      <div className="home-card lobby">
        <p className="muted">Código de la sala</p>
        <div className="room-code">{state.code}</div>
        <button className="btn" onClick={copy}>{copied ? '¡Link copiado!' : '📋 Copiar link para invitar'}</button>
        {mode === 'local' && <p className="hint">Modo local: abre otra pestaña con este link para sumar jugadores.</p>}

        <h2>Elige tu ficha</h2>
        <div className="token-picker">
          {TOKEN_LIST.map(({ t, name }) => {
            const owner = takenBy[t];
            const mine = owner && owner.id === me.id;
            return (
              <button
                key={t}
                className={`token-option ${mine ? 'selected' : ''}`}
                disabled={owner && !mine}
                onClick={() => act('chooseToken', { token: t })}
                title={owner && !mine ? `La tiene ${owner.name}` : name}
              >
                <Pawn token={t} color={owner ? owner.color : '#9ca3af'} size={44} />
                <span>{owner && !mine ? owner.name : name}</span>
              </button>
            );
          })}
        </div>

        <h2>
          Jugadores ({state.players.length}/{MAX_PLAYERS})
        </h2>
        <ul className="lobby-players">
          {state.players.map((p) => (
            <li key={p.id}>
              <Pawn token={p.token} color={p.color} size={34} />
              <span>{p.name}</span>
              {p.id === state.hostId && <span className="tag">anfitrión</span>}
              {p.id === me.id && <span className="tag me">tú</span>}
            </li>
          ))}
        </ul>

        {isHost ? (
          <button
            className="btn primary big"
            disabled={state.players.length < MIN_PLAYERS}
            onClick={() => act('start')}
          >
            {state.players.length < MIN_PLAYERS ? 'Esperando más jugadores…' : '¡Comenzar partida!'}
          </button>
        ) : (
          <p className="muted">Esperando a que el anfitrión comience la partida…</p>
        )}
        <button className="btn ghost" onClick={leave}>Salir de la sala</button>
      </div>
    </div>
  );
}
