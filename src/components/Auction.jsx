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
  const seller = au.seller && state.players.find((p) => p.id === au.seller);
  const passed = au.passed || [];
  const isSeller = au.seller === me.id;
  const iPassed = passed.includes(me.id);
  const canBid = !me.bankrupt && !isSeller && !iPassed;
  const waiting = state.players.filter((p) => !p.bankrupt && p.id !== au.seller && p.id !== au.bidder && !passed.includes(p.id));

  const bidCustom = () => {
    const lucas = Math.floor((Number(custom.replace(/\D/g, '')) || 0) / 1000);
    act('bid', { amount: lucas });
    setCustom('');
  };

  return (
    <div className="auction">
      <div className="auction-head">
        🔨 {seller ? `Remate de hipoteca de ${seller.name}` : 'Subasta por quiebra'}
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
      <div className="auction-note">
        {seller && <>El 50% de lo que se pague se lo lleva {isSeller ? 'tú' : seller.name}. </>}
        {isSeller && 'No puedes ofrecer por tu propia propiedad. '}
        {iPassed && 'Pasaste en esta subasta. '}
        {waiting.length > 0 && <>Faltan por decidir: {waiting.map((p) => p.name).join(', ')}.</>}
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
          {au.bidder !== me.id && (
            <button className="btn pass" onClick={() => act('auctionPass')}>
              🙅 Pasar
            </button>
          )}
        </div>
      )}
    </div>
  );
}
