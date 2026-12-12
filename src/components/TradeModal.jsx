import { useState } from 'react';
import { SQUARES, GROUPS, fmt } from '../game/board.js';

function PropPicker({ state, ownerId, selected, onToggle }) {
  const owned = Object.entries(state.props)
    .filter(([, pr]) => pr.owner === ownerId)
    .map(([i]) => Number(i))
    .sort((a, b) => a - b);
  if (!owned.length) return <p className="muted">Sin propiedades.</p>;
  return (
    <div className="picker">
      {owned.map((i) => {
        const sq = SQUARES[i];
        const pr = state.props[i];
        return (
          <label key={i} className="pick">
            <input type="checkbox" checked={selected.includes(i)} onChange={() => onToggle(i)} />
            <span className="dot" style={{ background: sq.type === 'property' ? GROUPS[sq.group].color : '#4b5563' }} />
            {sq.name}
            {pr.mortgaged && <small> (hip.)</small>}
            {pr.houses > 0 && <small> 🏠{pr.houses}</small>}
          </label>
        );
      })}
    </div>
  );
}

const toggle = (arr, i) => (arr.includes(i) ? arr.filter((x) => x !== i) : [...arr, i]);

export default function TradeModal({ state, me, act, onClose }) {
  const others = state.players.filter((p) => p.id !== me.id && !p.bankrupt);
  const [to, setTo] = useState(others[0] ? others[0].id : '');
  const [giveProps, setGiveProps] = useState([]);
  const [getProps, setGetProps] = useState([]);
  const [giveMoney, setGiveMoney] = useState('');
  const [getMoney, setGetMoney] = useState('');
  const other = state.players.find((p) => p.id === to);

  // El usuario escribe pesos; internamente usamos lucas (miles).
  const lucas = (v) => Math.floor((Number(String(v).replace(/\D/g, '')) || 0) / 1000);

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
        <div className="actions row">
          <button className="btn primary" disabled={!to} onClick={submit}>Enviar oferta</button>
          <button className="btn ghost" onClick={onClose}>Cancelar</button>
        </div>
      </div>
    </div>
  );
}
