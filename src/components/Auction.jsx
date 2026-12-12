import { useState } from 'react';
import { SQUARES, fmt } from '../game/board.js';
import DeedCard from './DeedCard.jsx';

export default function Auction({ state, me, act, now }) {
  const au = state.auction;
  const [custom, setCustom] = useState('');
  const sq = SQUARES[au.square];
  const bidder = au.bidder && state.players.find((p) => p.id === au.bidder);
  const left = Math.max(0, au.endsAt - now);
  const minimum = au.bidder ? au.bid + 1 : au.min;
  const base = au.bidder ? au.bid : au.min;
  const options = au.bidder ? [base + 10, base + 50, base + 100] : [base, base + 50, base + 100];
  const canBid = !me.bankrupt;

  const bidCustom = () => {
    const lucas = Math.floor((Number(custom.replace(/\D/g, '')) || 0) / 1000);
    act('bid', { amount: lucas });
    setCustom('');
  };

  return (
    <div className="auction">
      <div className="auction-head">
        🔨 Subasta por quiebra
        {au.queue.length > 0 && <small> · quedan {au.queue.length} más</small>}
      </div>
      <div className="auction-body">
        <DeedCard i={au.square} pr={null} />
        <div className="auction-info">
          <div className="muted">Valor base {fmt(sq.price)} · parte en {fmt(au.min)}</div>
          <div className="auction-bid">{au.bidder ? fmt(au.bid) : 'Sin ofertas'}</div>
          {bidder && (
            <div>
              Va ganando <b style={{ color: bidder.color }}>{bidder.name}</b>
              {bidder.id === me.id && ' (tú)'}
            </div>
          )}
          <div className="timer-bar">
            <span style={{ width: `${Math.min(100, (left / 12000) * 100)}%` }} />
          </div>
          <div className="muted">{Math.ceil(left / 1000)} s</div>
        </div>
      </div>
      {canBid && (
        <div className="auction-actions">
          {options.map((v) => (
            <button key={v} className="btn primary" disabled={me.money < v || left === 0} onClick={() => act('bid', { amount: v })}>
              {fmt(v)}
            </button>
          ))}
          <div className="custom-bid">
            <input
              inputMode="numeric"
              placeholder={`Otra (mín. ${fmt(minimum)})`}
              value={custom}
              onChange={(e) => setCustom(e.target.value)}
              onKeyDown={(e) => e.key === 'Enter' && bidCustom()}
            />
            <button className="btn" onClick={bidCustom}>Ofrecer</button>
          </div>
        </div>
      )}
    </div>
  );
}
