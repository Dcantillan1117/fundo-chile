import { useState } from 'react';
import { fmt } from '../game/board.js';
import { propsOf } from '../game/engine.js';
import DeedCard from './DeedCard.jsx';

function PropPicker({ state, ownerId, selected, onToggle }) {
  const owned = propsOf(state, ownerId);
  if (!owned.length) return <p className="muted">Sin propiedades.</p>;
  return (
    <div className="picker">
      {owned.map((i) => (
        <DeedCard key={i} i={i} pr={state.props[i]} selected={selected.includes(i)} onClick={() => onToggle(i)} className="small" />
      ))}
    </div>
  );
}

const toggle = (arr, i) => (arr.includes(i) ? arr.filter((x) => x !== i) : [...arr, i]);
// El usuario escribe pesos; internamente usamos lucas (miles).
const lucas = (v) => Math.floor((Number(String(v).replace(/\D/g, '')) || 0) / 1000);

export default function TradeModal({ state, me, act, onClose, forced = false }) {
  const others = state.players.filter((p) => p.id !== me.id && !p.bankrupt);
  const [to, setTo] = useState(others[0] ? others[0].id : '');
  const [giveProps, setGiveProps] = useState([]);
  const [getProps, setGetProps] = useState([]);
  const [giveMoney, setGiveMoney] = useState('');
  const [getMoney, setGetMoney] = useState('');
  const other = state.players.find((p) => p.id === to);

  const giveEmpty = !giveProps.length && !lucas(giveMoney);
  const getEmpty = !getProps.length && !lucas(getMoney);

  const submit = async () => {
    const r = await act('proposeTrade', {
      to,
      give: { money: lucas(giveMoney), props: giveProps },
      get: { money: lucas(getMoney), props: getProps },
    });
    if (!r.error) onClose();
  };

  return (
    <div className="modal-bg" onClick={onClose}>
      <div className="modal trade" onClick={(e) => e.stopPropagation()}>
        <h3>🤝 Proponer intercambio</h3>
        {forced && (
          <p className="hint">
            Ronda de negocios: el banco ya no tiene propiedades y no tienes ninguna zona completa. Propón un intercambio para poder tirar los dados.
          </p>
        )}
        <label>Con quién</label>
        <select
          value={to}
          onChange={(e) => {
            setTo(e.target.value);
            setGetProps([]);
          }}
        >
          {others.map((p) => (
            <option key={p.id} value={p.id}>
              {p.token} {p.name} ({fmt(p.money)})
            </option>
          ))}
        </select>
        <div className="trade-cols">
          <div>
            <h4>Tú entregas</h4>
            <PropPicker state={state} ownerId={me.id} selected={giveProps} onToggle={(i) => setGiveProps(toggle(giveProps, i))} />
            <input inputMode="numeric" placeholder="Plata en pesos, ej: 100000" value={giveMoney} onChange={(e) => setGiveMoney(e.target.value)} />
          </div>
          <div>
            <h4>{other ? other.name : 'El otro'} entrega</h4>
            {other && <PropPicker state={state} ownerId={other.id} selected={getProps} onToggle={(i) => setGetProps(toggle(getProps, i))} />}
            <input inputMode="numeric" placeholder="Plata en pesos, ej: 50000" value={getMoney} onChange={(e) => setGetMoney(e.target.value)} />
          </div>
        </div>
        {(giveEmpty || getEmpty) && (
          <p className="muted">Los dos lados tienen que entregar algo (propiedades o plata).</p>
        )}
        <div className="actions row">
          <button className="btn primary" disabled={!to || giveEmpty || getEmpty} onClick={submit}>Enviar oferta</button>
          <button className="btn ghost" onClick={onClose}>Cancelar</button>
        </div>
      </div>
    </div>
  );
}
