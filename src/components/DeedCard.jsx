import { SQUARES, GROUPS, PORT_RENT, MORTGAGE_LAPS, propertyRents, fmt } from '../game/board.js';

// Tarjeta de propiedad (título de dominio). size: "mini" para la mano, "full" para el detalle.
export default function DeedCard({ i, pr, onClick, selected = false, className = '' }) {
  const sq = SQUARES[i];
  const color = sq.type === 'property' ? GROUPS[sq.group].color : sq.type === 'port' ? '#1e3a5f' : '#4b5563';
  const icon = sq.type === 'port' ? '⚓' : sq.type === 'utility' ? sq.icon : null;
  let line;
  if (sq.type === 'property') line = `Arriendo ${fmt(propertyRents(sq)[pr && pr.houses ? pr.houses : 0])}`;
  else if (sq.type === 'port') line = `Desde ${fmt(PORT_RENT[1])}`;
  else line = 'Según los dados';

  return (
    <button
      className={`deed-card ${pr && pr.mortgaged ? 'mortgaged' : ''} ${selected ? 'selected' : ''} ${className}`}
      onClick={onClick}
      type="button"
      title={sq.name}
    >
      <div className="dc-head" style={{ background: color }}>
        {sq.type === 'property' ? <small>{GROUPS[sq.group].name}</small> : <span className="dc-icon">{icon}</span>}
        <b>{sq.name}</b>
      </div>
      <div className="dc-body">
        <span>{line}</span>
        {pr && pr.houses > 0 && <span className="dc-houses">{pr.houses === 5 ? '🏢' : '🏠'.repeat(pr.houses)}</span>}
        <span className="dc-price">{fmt(sq.price)}</span>
      </div>
      {pr && pr.mortgaged && <div className="dc-stamp">HIPOTECADA</div>}
      {pr && pr.mortgaged && (
        <div className={`dc-laps ${(pr.laps || 0) >= MORTGAGE_LAPS - 1 ? 'warn' : ''}`} title="Vueltas por la Salida antes del remate">
          Vuelta {pr.laps || 0} de {MORTGAGE_LAPS}
        </div>
      )}
    </button>
  );
}
