import { useState } from 'react';

export default function Home({ mode, initialCode, missing, onCreate, onJoin, onClearMissing }) {
  const [name, setName] = useState(() => localStorage.getItem('fc:name') || '');
  const [code, setCode] = useState(initialCode || '');
  const [busy, setBusy] = useState(false);

  const run = async (fn) => {
    if (!name.trim()) return document.getElementById('name').focus();
    localStorage.setItem('fc:name', name.trim());
    setBusy(true);
    try {
      await fn();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="home">
      <div className="home-card">
        <div className="logo">
          <span className="logo-icon">🗿</span>
          <h1>Fundo Chile</h1>
          <p>Compra, arrienda y construye de Arica a Punta Arenas.</p>
        </div>

        {missing && (
          <div className="notice">
            La sala {initialCode} ya no existe. <button className="link" onClick={onClearMissing}>Cerrar</button>
          </div>
        )}

        <label htmlFor="name">Tu nombre</label>
        <input
          id="name"
          value={name}
          maxLength={16}
          placeholder="Ej: Pancho"
          onChange={(e) => setName(e.target.value)}
          autoComplete="off"
        />

        <button className="btn primary big" disabled={busy} onClick={() => run(() => onCreate(name))}>
          Crear sala nueva
        </button>

        <div className="divider"><span>o únete a una</span></div>

        <div className="join-row">
          <input
            value={code}
            maxLength={4}
            placeholder="CÓDIGO"
            className="code-input"
            onChange={(e) => setCode(e.target.value.toUpperCase())}
            onKeyDown={(e) => e.key === 'Enter' && run(() => onJoin(code, name))}
          />
          <button className="btn" disabled={busy || code.length !== 4} onClick={() => run(() => onJoin(code, name))}>
            Unirse
          </button>
        </div>

        {mode === 'local' && (
          <p className="hint">
            ⚠️ Modo local: Firebase no está configurado, así que solo se puede jugar entre pestañas de este navegador.
          </p>
        )}
      </div>
    </div>
  );
}
