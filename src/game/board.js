// Datos del tablero de Fundo Chile. Todos los montos están en "lucas" (miles de pesos).

export const START_MONEY = 1500;
export const SALARY = 200;
export const JAIL_POS = 10;
export const JAIL_FINE = 50;
export const MAX_PLAYERS = 6;
export const MIN_PLAYERS = 2;

export const TOKEN_LIST = [
  { t: '🗿', name: 'Moai' },
  { t: '🐧', name: 'Pingüino' },
  { t: '🦙', name: 'Llama' },
  { t: '🥟', name: 'Empanada' },
  { t: '🌶️', name: 'Ají' },
  { t: '🚌', name: 'Micro' },
  { t: '🐴', name: 'Caballo' },
  { t: '🌋', name: 'Volcán' },
  { t: '⛵', name: 'Velero' },
  { t: '🎸', name: 'Guitarra' },
  { t: '🍇', name: 'Uva' },
  { t: '🦅', name: 'Cóndor' },
];
export const TOKENS = TOKEN_LIST.map((x) => x.t);
export const AUTO_END_MS = 5000;
export const AUCTION_MS = 12000;
export const AUCTION_EXTEND_MS = 6000;
// Tiempos de la animación de la jugada (los usa el motor para no cortar el turno antes de que termine).
export const STEP_MS = 170;
export const CARD_HOLD_MS = 2600;
export const JUMP_MS = 600;
export const MORTGAGE_LAPS = 3; // vueltas por la Salida antes de rematar una hipoteca
export const COLORS = ['#d52b1e', '#1e5fd5', '#1f9d55', '#e8a317', '#8e44ad', '#16a2b8'];

export const GROUPS = {
  ng: { name: 'Norte Grande', color: '#9c6b3c', house: 50 },
  nc: { name: 'Norte Chico', color: '#e3a32b', house: 50 },
  vc: { name: 'Valle Central', color: '#7cb342', house: 100 },
  sur: { name: 'Sur', color: '#2e7d5b', house: 100 },
  pat: { name: 'Patagonia', color: '#4f9fd6', house: 150 },
  cn: { name: 'Costa Norte', color: '#c2185b', house: 150 },
  cc: { name: 'Costa Central', color: '#e65100', house: 200 },
  stgo: { name: 'Santiago Oriente', color: '#283593', house: 200 },
};

const P = (name, group, price) => ({ type: 'property', name, group, price });

export const SQUARES = [
  { type: 'start', name: 'Salida', sub: 'Cobra tu sueldo' },
  P('Pozo Almonte', 'ng', 60),
  { type: 'card', deck: 'cosas', name: 'Cosas de Chile' },
  P('Tocopilla', 'ng', 60),
  { type: 'tax', name: 'Contribuciones', amount: 200 },
  { type: 'port', name: 'Puerto de Arica', price: 200 },
  P('Copiapó', 'nc', 100),
  { type: 'card', deck: 'fortuna', name: 'Fortuna' },
  P('Vallenar', 'nc', 100),
  P('Ovalle', 'nc', 120),
  { type: 'jail', name: 'Calabozo', sub: 'Solo de visita' },
  P('Chillán', 'vc', 140),
  { type: 'utility', name: 'Compañía de Luz', price: 150, icon: '💡' },
  P('Los Ángeles', 'vc', 140),
  P('Talca', 'vc', 160),
  { type: 'port', name: 'Puerto de Mejillones', price: 200 },
  P('Temuco', 'sur', 180),
  { type: 'card', deck: 'cosas', name: 'Cosas de Chile' },
  P('Valdivia', 'sur', 180),
  P('Puerto Montt', 'sur', 200),
  { type: 'free', name: 'Feriado Largo', sub: 'Descansa tranquilo' },
  P('Coyhaique', 'pat', 220),
  { type: 'card', deck: 'fortuna', name: 'Fortuna' },
  P('Puerto Natales', 'pat', 220),
  P('Punta Arenas', 'pat', 240),
  { type: 'port', name: 'Puerto San Antonio', price: 200 },
  P('La Serena', 'cn', 260),
  P('Iquique', 'cn', 260),
  { type: 'utility', name: 'Agua Potable', price: 150, icon: '🚰' },
  P('Antofagasta', 'cn', 280),
  { type: 'gotojail', name: 'Control de Carabineros', sub: 'Vas al calabozo' },
  P('Viña del Mar', 'cc', 300),
  P('Concepción', 'cc', 300),
  { type: 'card', deck: 'cosas', name: 'Cosas de Chile' },
  P('Valparaíso', 'cc', 320),
  { type: 'port', name: 'Puerto de Talcahuano', price: 200 },
  { type: 'card', deck: 'fortuna', name: 'Fortuna' },
  P('Providencia', 'stgo', 350),
  { type: 'tax', name: 'TAG Autopista', amount: 100 },
  P('Las Condes', 'stgo', 400),
];

export const BUYABLE = new Set(['property', 'port', 'utility']);

// Arriendo: sin casas, 1 a 4 casas, edificio (5).
const RENT_MULT = [1, 4, 11, 28, 38, 48];
export function propertyRents(sq) {
  const base = Math.max(4, Math.round(sq.price / 12));
  return RENT_MULT.map((m) => base * m);
}
export const PORT_RENT = [0, 25, 50, 100, 200];
export const UTILITY_MULT = [0, 4, 10];

export function groupSquares(group) {
  const out = [];
  SQUARES.forEach((sq, i) => {
    if (sq.type === 'property' && sq.group === group) out.push(i);
  });
  return out;
}

export function squaresOfType(type) {
  const out = [];
  SQUARES.forEach((sq, i) => {
    if (sq.type === type) out.push(i);
  });
  return out;
}

export const CARDS = {
  fortuna: [
    { text: 'Avanza a la Salida y cobra tu sueldo.', kind: 'moveTo', to: 0 },
    { text: '¡Te ganaste el Kino! Cobra $150.000.', kind: 'money', amount: 150 },
    { text: 'Multa por exceso de velocidad. Paga $15.000.', kind: 'money', amount: -15 },
    { text: 'Te vas de vacaciones a Punta Arenas.', kind: 'moveTo', to: 24 },
    { text: 'Te invitaron a un asado en Las Condes. Avanza hasta allá.', kind: 'moveTo', to: 39 },
    { text: 'Te equivocaste de micro. Retrocede 3 casillas.', kind: 'moveBy', steps: -3 },
    { text: 'Te pillaron evadiendo el pasaje. Vas al calabozo.', kind: 'jail' },
    { text: 'Un amigo abogado te saca del calabozo. Guarda esta tarjeta.', kind: 'jailFree' },
    { text: 'Bono de invierno: cobra $50.000.', kind: 'money', amount: 50 },
    { text: 'Temporal en tus propiedades: paga $25.000 por casa y $100.000 por edificio.', kind: 'repairs', house: 25, hotel: 100 },
    { text: 'Te eligieron presidente de la junta de vecinos. Paga $50.000 a cada jugador.', kind: 'payEach', amount: 50 },
    { text: 'Tomas el bus a Chillán a comprar longanizas.', kind: 'moveTo', to: 11 },
    { text: 'Te contrataron en el Puerto San Antonio. Avanza hasta allá.', kind: 'moveTo', to: 25 },
    { text: 'Ganaste un premio en la Teletón por tu donación récord. Cobra $100.000.', kind: 'money', amount: 100 },
  ],
  cosas: [
    { text: 'Aguinaldo de Fiestas Patrias: cobra $100.000.', kind: 'money', amount: 100 },
    { text: 'Operación Renta: te devuelven $20.000.', kind: 'money', amount: 20 },
    { text: '¡Es tu cumpleaños! Cada jugador te da $10.000.', kind: 'collectEach', amount: 10 },
    { text: 'Consulta médica de urgencia. Paga $50.000.', kind: 'money', amount: -50 },
    { text: 'Heredaste de la tía de Rancagua: cobra $100.000.', kind: 'money', amount: 100 },
    { text: 'Ganaste el concurso de cueca del colegio: cobra $10.000.', kind: 'money', amount: 10 },
    { text: 'Vendiste empanadas para el 18: cobra $50.000.', kind: 'money', amount: 50 },
    { text: 'Se te pasó el permiso de circulación. Paga $50.000.', kind: 'money', amount: -50 },
    { text: 'Tu compadre te saca del calabozo. Guarda esta tarjeta.', kind: 'jailFree' },
    { text: 'Carrete con ruidos molestos: vas al calabozo.', kind: 'jail' },
    { text: 'Avanza a la Salida y cobra tu sueldo.', kind: 'moveTo', to: 0 },
    { text: 'Arreglos tras el temblor: paga $40.000 por casa y $115.000 por edificio.', kind: 'repairs', house: 40, hotel: 115 },
    { text: 'Pagaste el TAG atrasado. Paga $100.000.', kind: 'money', amount: -100 },
    { text: 'Ganaste un sorteo en la feria: cobra $25.000.', kind: 'money', amount: 25 },
  ],
};

export function fmt(n) {
  const sign = n < 0 ? '-' : '';
  const digits = String(Math.round(Math.abs(n) * 1000)).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return `${sign}$${digits}`;
}
