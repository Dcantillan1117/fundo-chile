import { SQUARES, GROUPS, PORT_RENT, UTILITY_MULT, MORTGAGE_LAPS, propertyRents, groupSquares, fmt } from '../game/board.js';
import { unmortgageCost } from '../game/engine.js';

const DESCRIPTIONS = {
  start: 'Cada vez que pasas por aquí cobras tu sueldo de $200.000.',
  jail: 'Si caes aquí solo estás de visita. Para salir del calabozo: saca dobles, paga la fianza o usa una tarjeta.',
  free: 'No pasa nada. Aprovecha de descansar.',
  gotojail: 'Te llevan directo al calabozo, sin pasar por la Salida.',
  card: 'Saca una tarjeta y haz lo que dice.',
};

export default function SquareModal({ state, me, i, act, onClose }) {
  const sq = SQUARES[i];
  const pr = state.props[i];
  const owner = pr && state.players.find((p) => p.id === pr.owner);
  const mine = owner && owner.id === me.id && state.status === 'playing' && !me.bankrupt;
  const color = sq.type === 'property' ? GROUPS[sq.group].color : '#374151';

  return (
    <div className="modal-bg" onClick={onClose}>
      <div className="modal deed" onClick={(e) => e.stopPropagation()}>
        <div className="deed-head" style={{ background: color }}>
          {sq.type === 'property' && <small>{GROUPS[sq.group].name}</small>}
          <h3>{sq.name}</h3>
        </div>
        <div className="deed-body">
          {sq.type === 'property' && (
            <>
              <table>
                <tbody>
                  {propertyRents(sq).map((r, h) => (
                    <tr key={h} className={pr && pr.houses === h ? 'hl' : ''}>
                      <td>{h === 0 ? 'Arriendo' : h === 5 ? 'Con edificio' : `Con ${h} casa${h > 1 ? 's' : ''}`}</td>
                      <td>{fmt(r)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <p className="muted">
                Con toda la zona ({groupSquares(sq.group).map((g) => SQUARES[g].name).join(', ')}) el arriendo sin casas se duplica.
                Cada casa cuesta {fmt(GROUPS[sq.group].house)}.
              </p>
            </>
          )}
          {sq.type === 'port' && (
            <table>
              <tbody>
                {PORT_RENT.slice(1).map((r, n) => (
                  <tr key={n}>
                    <td>Con {n + 1} puerto{n ? 's' : ''}</td>
                    <td>{fmt(r)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          {sq.type === 'utility' && (
            <p>
              Arriendo: {UTILITY_MULT[1]} veces lo que salió en los dados (×1.000). Con los dos servicios, {UTILITY_MULT[2]} veces.
            </p>
          )}
          {sq.type === 'tax' && <p>Paga {fmt(sq.amount)} al fisco.</p>}
          {DESCRIPTIONS[sq.type] && <p>{DESCRIPTIONS[sq.type]}</p>}

          {sq.price && (
            <div className="deed-info">
              <div>Precio: <b>{fmt(sq.price)}</b></div>
              <div>Hipoteca: {fmt(sq.price / 2)}</div>
              <div>
                Dueño:{' '}
                {owner ? (
                  <b style={{ color: owner.color }}>{owner.token} {owner.name}</b>
                ) : (
                  'el banco'
                )}
                {pr && pr.mortgaged && ' (hipotecada)'}
              </div>
              {pr && pr.mortgaged && (
                <div className="debt">
                  Lleva {pr.laps || 0} de {MORTGAGE_LAPS} vueltas por la Salida. Si no se levanta la hipoteca antes de la vuelta{' '}
                  {MORTGAGE_LAPS}, se remata entre los demás y el dueño recibe el 50%.
                </div>
              )}
            </div>
          )}

          {mine && (
            <div className="actions grid2">
              {sq.type === 'property' && (
                <>
                  <button className="btn primary" disabled={pr.houses >= 5 || pr.mortgaged} onClick={() => act('build', { square: i })}>
                    {pr.houses === 4 ? '🏢 Edificio' : '🏠 Casa'} ({fmt(GROUPS[sq.group].house)})
                  </button>
                  <button className="btn" disabled={pr.houses === 0} onClick={() => act('sellHouse', { square: i })}>
                    Vender casa (+{fmt(GROUPS[sq.group].house / 2)})
                  </button>
                </>
              )}
              {pr.mortgaged ? (
                <button className="btn" onClick={() => act('unmortgage', { square: i })}>
                  Levantar hipoteca ({fmt(unmortgageCost(sq))})
                </button>
              ) : (
                <button className="btn" disabled={pr.houses > 0} onClick={() => act('mortgage', { square: i })}>
                  Hipotecar (+{fmt(sq.price / 2)})
                </button>
              )}
            </div>
          )}
        </div>
        <button className="btn ghost close" onClick={onClose}>Cerrar</button>
      </div>
    </div>
  );
}
