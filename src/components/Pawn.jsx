// Ficha de jugador: base de color con la figura encima, bien visible.
export default function Pawn({ token, color, size = 36, active = false, className = '' }) {
  return (
    <span
      className={`pawn ${active ? 'active' : ''} ${className}`}
      style={{ '--c': color, '--s': typeof size === 'number' ? `${size}px` : size }}
    >
      <span className="pawn-fig">{token}</span>
      <span className="pawn-base" />
    </span>
  );
}
