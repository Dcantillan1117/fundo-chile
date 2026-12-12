// Dados con puntos dibujados (se ven igual en todos los equipos, a diferencia de los emojis).
const PIPS = {
  1: [5],
  2: [1, 9],
  3: [1, 5, 9],
  4: [1, 3, 7, 9],
  5: [1, 3, 5, 7, 9],
  6: [1, 3, 4, 6, 7, 9],
};

function Die({ n, delay }) {
  return (
    <div className="die" style={{ animationDelay: `${delay}ms` }}>
      {Array.from({ length: 9 }, (_, k) => (
        <span key={k} className={PIPS[n].includes(k + 1) ? 'pip' : ''} />
      ))}
    </div>
  );
}

export default function Dice({ dice, rollId }) {
  return (
    <div className="dice" key={rollId}>
      <Die n={dice[0]} delay={0} />
      <Die n={dice[1]} delay={80} />
    </div>
  );
}
