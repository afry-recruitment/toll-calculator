import React, { useEffect, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { formatPassageTime, formatRuleDate, parsePassageTime } from './passageDate.js';
import './style.css';

const vehicleTypes = [
  ['CAR', 'Bil'],
  ['MOTORBIKE', 'Motorcykel'],
  ['TRACTOR', 'Traktor'],
  ['EMERGENCY', 'Utryckningsfordon'],
  ['DIPLOMAT', 'Diplomatfordon'],
  ['FOREIGN', 'Utländskt fordon'],
  ['MILITARY', 'Militärfordon'],
];

function localDateTimeValue() {
  const parts = new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'Europe/Stockholm',
    year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
  }).formatToParts(new Date());
  const value = Object.fromEntries(parts.map(({ type, value: part }) => [type, part]));
  return `${value.year}-${value.month}-${value.day}T${value.hour}:${value.minute}`;
}

async function api(path, options = {}) {
  const response = await fetch(path, {
    ...options,
    headers: {
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      ...options.headers,
    },
  });

  if (!response.ok) {
    let message = `Servern svarade med HTTP ${response.status}.`;
    try {
      const body = await response.json();
      message = body.detail || body.message || message;
    } catch {
      // Keep the HTTP status message when the server does not return JSON.
    }
    throw new Error(message);
  }

  return response.status === 204 ? null : response.json();
}

function App() {
  const [page, setPage] = useState('simulation');

  return (
    <main className="app-shell">
      <header className="page-header">
        <div>
          <p className="eyebrow">ÖVNINGSAPPLIKATION</p>
          <h1>Tullavgiftskalkylator</h1>
        </div>
        <nav aria-label="Huvudmeny">
          <button
            className={page === 'admin' ? 'nav-button active' : 'nav-button'}
            onClick={() => setPage('admin')}
            type="button"
          >
            Administration
          </button>
          <button
            className={page === 'simulation' ? 'nav-button active' : 'nav-button'}
            onClick={() => setPage('simulation')}
            type="button"
          >
            Simulera trafik
          </button>
        </nav>
      </header>

      {page === 'admin' ? <AdminPage /> : <SimulationPage />}
    </main>
  );
}

function AdminPage() {
  const [adminTab, setAdminTab] = useState('fees');
  const [settings, setSettings] = useState({ maxDailyFee: 60 });
  const [periods, setPeriods] = useState([]);
  const [vehicles, setVehicles] = useState([]);
  const [exemptions, setExemptions] = useState([]);
  const [savingExemption, setSavingExemption] = useState(false);
  const [periodDialogOpen, setPeriodDialogOpen] = useState(false);
  const [periodError, setPeriodError] = useState('');
  const [savingPeriod, setSavingPeriod] = useState(false);
  const [registrationNumber, setRegistrationNumber] = useState('');
  const [vehicleType, setVehicleType] = useState('CAR');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  async function loadAdminData() {
    const [loadedSettings, loadedPeriods, loadedVehicles, loadedExemptions] = await Promise.all([
      api('/api/admin/settings'),
      api('/api/admin/toll-periods'),
      api('/api/vehicles'),
      api('/api/admin/vehicle-type-exemptions'),
    ]);
    setSettings(loadedSettings);
    setPeriods(loadedPeriods);
    setVehicles(loadedVehicles);
    setExemptions(loadedExemptions);
  }

  useEffect(() => {
    loadAdminData().catch((loadError) => setError(loadError.message));
  }, []);

  async function saveSettings(event) {
    event.preventDefault();
    setMessage('');
    setError('');
    try {
      const updated = await api('/api/admin/settings', {
        method: 'PUT',
        body: JSON.stringify({ maxDailyFee: Number(settings.maxDailyFee) }),
      });
      setSettings(updated);
      setMessage('Maxavgiften har sparats och gäller från nästa dygns början, svensk tid.');
    } catch (saveError) {
      setError(saveError.message);
    }
  }

  async function addPeriod(period) {
    setMessage('');
    setError('');
    setPeriodError('');
    if (period.stopTime <= period.startTime) {
      setPeriodError('Stopptiden måste vara efter starttiden och inom samma dygn.');
      return;
    }
    setSavingPeriod(true);
    try {
      const created = await api('/api/admin/toll-periods', {
        method: 'POST',
        body: JSON.stringify({ ...period, fee: Number(period.fee) }),
      });
      setPeriods((current) => [...current, created].sort((a, b) => a.startTime.localeCompare(b.startTime)));
      setPeriodDialogOpen(false);
      setMessage('Tidsperioden har lagts till.');
    } catch (createError) {
      setPeriodError(createError.message);
    } finally {
      setSavingPeriod(false);
    }
  }

  async function archivePeriod(id) {
    if (!window.confirm('Arkivera perioden nu? Den slutar gälla direkt. Tiden saknar avgift tills en ny period läggs till.')) return;
    setMessage('');
    setError('');
    setSavingPeriod(true);
    try {
      const archived = await api(`/api/admin/toll-periods/${id}/archive`, { method: 'POST' });
      setPeriods((current) => current.map((period) => period.id === id ? archived : period));
      setMessage('Tidsperioden har arkiverats.');
    } catch (archiveError) {
      setError(archiveError.message);
    } finally {
      setSavingPeriod(false);
    }
  }

  async function registerVehicle(event) {
    event.preventDefault();
    setMessage('');
    setError('');
    try {
      const vehicle = await api('/api/vehicles', {
        method: 'POST',
        body: JSON.stringify({ registrationNumber, vehicleType }),
      });
      setVehicles((current) => [...current, vehicle]
        .sort((a, b) => a.registrationNumber.localeCompare(b.registrationNumber)));
      setRegistrationNumber('');
      setMessage(`Fordon ${vehicle.registrationNumber} har registrerats.`);
    } catch (registerError) {
      setError(registerError.message);
    }
  }

  async function saveExemption(type, tollFree) {
    setError('');
    setMessage('');
    setSavingExemption(true);
    try {
      const saved = await api(`/api/admin/vehicle-type-exemptions/${type}`, {
        method: 'PUT',
        body: JSON.stringify({ tollFree }),
      });
      setExemptions((current) => current.map((item) => item.vehicleType === type ? saved : item));
      setMessage(`Avgiftsbefrielse för ${vehicleLabel(type).toLowerCase()} har sparats.`);
    } catch (saveError) {
      setError(saveError.message);
    } finally {
      setSavingExemption(false);
    }
  }

  return (
    <section>
      <div className="section-heading">
        <p className="eyebrow">INSTÄLLNINGAR</p>
        <h2>Administration</h2>
        <p>Ändringar sparas i H2 och används direkt av trafiksimuleringen.</p>
      </div>

      <div className="admin-tabs" role="group" aria-label="Administrationsflikar">
        <button type="button" className={`admin-tab${adminTab === 'fees' ? ' active' : ''}`}
          aria-pressed={adminTab === 'fees'} onClick={() => setAdminTab('fees')}>Avgifter</button>
        <button type="button" className={`admin-tab${adminTab === 'vehicles' ? ' active' : ''}`}
          aria-pressed={adminTab === 'vehicles'} onClick={() => setAdminTab('vehicles')}>Fordon</button>
        <button type="button" className={`admin-tab${adminTab === 'settings' ? ' active' : ''}`}
          aria-pressed={adminTab === 'settings'} onClick={() => setAdminTab('settings')}>Inställningar</button>
      </div>

      {error && <p className="notice error" role="alert">{error}</p>}
      {message && <p className="notice success" role="status">{message}</p>}

      <div hidden={adminTab !== 'fees'}>
      <section className="card">
        <div className="card-heading">
          <div>
            <h3>Tullavgiftsperioder</h3>
            <p>Perioderna gäller återkommande under avgiftspliktiga dagar.</p>
          </div>
          <button type="button" className="secondary-button" disabled={savingPeriod}
            onClick={() => { setPeriodError(''); setPeriodDialogOpen(true); }}>
            Lägg till period
          </button>
        </div>
        <div className="table-scroll">
          <table>
            <thead>
              <tr>
                <th>Starttid</th>
                <th>Stopptid</th>
                <th>Avgift (kr)</th>
                <th>Skapad</th>
                <th>Arkiverad</th>
                <th aria-label="Åtgärder" />
              </tr>
            </thead>
            <tbody>
              {periods.map((period) => (
                <tr key={period.id}>
                  <td>{period.startTime.slice(0, 5)}</td>
                  <td>{period.stopTime.slice(0, 5)}</td>
                  <td>{period.fee}</td>
                  <td>{period.createdAt ? formatRuleDate(period.createdAt) : 'Okänt (befintlig period)'}</td>
                  <td>{period.archivedAt ? formatRuleDate(period.archivedAt) : 'Aktiv'}</td>
                  <td className="actions">
                    {!period.archivedAt && <button type="button" disabled={savingPeriod}
                      onClick={() => archivePeriod(period.id)}>Arkivera</button>}
                  </td>
                </tr>
              ))}
              {periods.length === 0 && (
                <tr><td colSpan="6" className="empty-state">Inga tullperioder har lagts till.</td></tr>
              )}
            </tbody>
          </table>
        </div>
        <p className="hint">Perioder börjar gälla när de skapas och slutar gälla när de arkiveras. Arkiverade perioder bevaras för äldre passager. Om ingen aktiv period täcker en tid är avgiften 0 kr.</p>
      </section>
      </div>

      <div hidden={adminTab !== 'settings'}>
      <section className="card">
        <h3>Maxavgift per dag</h3>
        <p className="hint">En ändring börjar gälla vid nästa dygns början, svensk tid.</p>
        <form className="inline-form" onSubmit={saveSettings}>
          <label>
            Senast sparad maxavgift (kr)
            <input
              type="number"
              min="0"
              step="1"
              required
              value={settings.maxDailyFee}
              onChange={(event) => setSettings({ maxDailyFee: event.target.value })}
            />
          </label>
          <button type="submit">Spara maxavgift</button>
        </form>
      </section>
      <section className="card">
        <div className="card-heading">
          <div>
            <h3>Avgiftsbefrielse per fordonstyp</h3>
            <p>Gäller alla fordon av typen från och med ändringen. Äldre passager behåller tidigare regel.</p>
          </div>
        </div>
        <div className="table-scroll">
          <table>
            <thead><tr><th>Fordonstyp</th><th>Avgiftsbefriad</th></tr></thead>
            <tbody>
              {vehicleTypes.map(([type, label]) => {
                const exemption = exemptions.find((item) => item.vehicleType === type);
                return exemption && (
                  <tr key={type}>
                    <td>{label}</td>
                    <td>
                      <input type="checkbox" className="exemption-checkbox"
                        aria-label={`${label} avgiftsbefriad`}
                        checked={exemption.tollFree} disabled={savingExemption}
                        onChange={(event) => saveExemption(type, event.target.checked)} />
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>
      </div>
      <div hidden={adminTab !== 'vehicles'}>
      <section className="card">
        <div className="card-heading">
          <div>
            <h3>Registrerade fordon</h3>
            <p>Endast registreringsnummer i listan kan väljas i trafiksimuleringen.</p>
          </div>
        </div>
        <form className="inline-form vehicle-form" onSubmit={registerVehicle}>
          <label>
            Registreringsnummer
            <input
              value={registrationNumber}
              onChange={(event) => setRegistrationNumber(event.target.value.toUpperCase())}
              maxLength="12"
              pattern="[A-Za-z0-9-]{2,12}"
              placeholder="ABC123"
              required
            />
          </label>
          <label>
            Fordonstyp
            <select value={vehicleType} onChange={(event) => setVehicleType(event.target.value)}>
              {vehicleTypes.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
          </label>
          <button type="submit">Registrera fordon</button>
        </form>
        <div className="vehicle-list">
          {vehicles.map((vehicle) => (
            <div className="vehicle-row" key={vehicle.id}>
              <span><strong>{vehicle.registrationNumber}</strong> · {vehicleLabel(vehicle.vehicleType)}</span>
            </div>
          ))}
          {vehicles.length === 0 && <p className="empty-state">Inga fordon registrerade ännu.</p>}
        </div>
      </section>
      </div>
      {periodDialogOpen && <PeriodDialog saving={savingPeriod} error={periodError}
        onSave={addPeriod} onCancel={() => setPeriodDialogOpen(false)} />}
    </section>
  );
}

function PeriodDialog({ saving, error, onSave, onCancel }) {
  const dialog = useRef(null);
  const [period, setPeriod] = useState({ startTime: '', stopTime: '', fee: '' });
  useEffect(() => { dialog.current.showModal(); }, []);
  return (
    <dialog ref={dialog} aria-labelledby="period-dialog-title" onCancel={(event) => {
      event.preventDefault();
      if (!saving) onCancel();
    }}>
      <form className="passage-dialog" onSubmit={(event) => { event.preventDefault(); onSave(period); }}>
        <h3 id="period-dialog-title">Lägg till period</h3>
        <label>Starttid<input type="time" required autoFocus disabled={saving} value={period.startTime}
          onChange={(event) => setPeriod({ ...period, startTime: event.target.value })} /></label>
        <label>Stopptid<input type="time" required disabled={saving} value={period.stopTime}
          onChange={(event) => setPeriod({ ...period, stopTime: event.target.value })} /></label>
        <label>Avgift (kr)<input type="number" min="0" step="1" required disabled={saving} value={period.fee}
          onChange={(event) => setPeriod({ ...period, fee: event.target.value })} /></label>
        <p className="hint">Perioden gäller från att den sparas. Aktiva perioder får inte överlappa.</p>
        {error && <p className="notice error" role="alert">{error}</p>}
        <div className="dialog-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={saving}>Avbryt</button>
          <button type="submit" disabled={saving}>{saving ? 'Sparar…' : 'OK'}</button>
        </div>
      </form>
    </dialog>
  );
}

function SimulationPage() {
  const [vehicles, setVehicles] = useState([]);
  const [vehicleId, setVehicleId] = useState('');
  const [shownVehicleId, setShownVehicleId] = useState('');
  const [month, setMonth] = useState(() => localDateTimeValue().slice(0, 7));
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [loadingVehicles, setLoadingVehicles] = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [modalError, setModalError] = useState('');

  useEffect(() => {
    api('/api/vehicles')
      .then((registeredVehicles) => {
        setVehicles(registeredVehicles);
        setVehicleId(String(registeredVehicles[0]?.id || ''));
      })
      .catch((loadError) => setError(loadError.message))
      .finally(() => setLoadingVehicles(false));
  }, []);

  const validMonth = /^(19\d{2}|[2-9]\d{3})-(0[1-9]|1[0-2])$/.test(month);

  useEffect(() => {
    if (!shownVehicleId || !validMonth) {
      setResult(null);
      setLoading(false);
      return undefined;
    }
    let active = true;
    setResult(null);
    setError('');
    setLoading(true);
    api(`/api/vehicles/${shownVehicleId}/passages/summary?month=${encodeURIComponent(month)}`)
      .then((loaded) => { if (active) setResult(loaded); })
      .catch((loadError) => { if (active) setError(loadError.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [shownVehicleId, month, validMonth, revision]);

  function showPassages() {
    setError('');
    setShownVehicleId(vehicleId);
    setRevision((value) => value + 1);
  }

  async function addPassage(passageTime) {
    setModalError('');
    setSaving(true);
    try {
      await api(`/api/vehicles/${shownVehicleId}/passages`, {
        method: 'POST',
        body: JSON.stringify({ passageTime }),
      });
      setResult(null);
      setModalOpen(false);
      setMonth(passageTime.slice(0, 7));
      setRevision((value) => value + 1);
    } catch (saveError) {
      setModalError(saveError.message);
    } finally {
      setSaving(false);
    }
  }

  async function deletePassage(id) {
    setError('');
    setLoading(true);
    try {
      await api(`/api/vehicles/${shownVehicleId}/passages/${id}`, { method: 'DELETE' });
      setResult(null);
      setRevision((value) => value + 1);
    } catch (deleteError) {
      setError(deleteError.message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <section>
      <div className="section-heading">
        <p className="eyebrow">TRAFIKTEST</p>
        <h2>Simulera trafik</h2>
        <p>Lägg till ett fordons passager och se sammanlagd avgift per dag.</p>
      </div>

      {error && <p className="notice error" role="alert">{error}</p>}
      {loadingVehicles ? <p>Laddar fordon…</p> : vehicles.length === 0 && !error ? (
        <section className="card empty-prompt">
          <h3>Inga fordon att simulera</h3>
          <p>Registrera ett fordon under Administration innan du börjar simulera trafik.</p>
        </section>
      ) : vehicles.length > 0 && (
        <section className="card simulation-form">
          <div className="inline-form vehicle-selector">
            <label>
              Registrerat fordon
              <select
                value={vehicleId}
                disabled={loading || saving}
                onChange={(event) => {
                  setVehicleId(event.target.value);
                  setShownVehicleId('');
                  setResult(null);
                  setError('');
                }}
              >
                {vehicles.map((vehicle) => (
                  <option key={vehicle.id} value={vehicle.id}>
                    {vehicle.registrationNumber} · {vehicleLabel(vehicle.vehicleType)}
                  </option>
                ))}
              </select>
            </label>
            <button type="button" onClick={showPassages} disabled={loading || saving}>
              Visa passage för fordon
            </button>
          </div>

          {shownVehicleId && (
            <>
              {result && (
                <section className="total-panel" role="status">
                  <p>Summa för {result.month}</p>
                  <strong>{result.totalFee} kr</strong>
                  <span>Den ordinarie avgiften visas per passage. Dagssumman kan vara lägre på grund av entimmesregeln och dagstaket.</span>
                </section>
              )}
              <div className="passage-heading">
                <h3>Passager</h3>
                <button type="button" className="secondary-button" disabled={loading || saving}
                  onClick={() => { setModalError(''); setModalOpen(true); }}>
                  Lägg till passage
                </button>
              </div>
              <label className="month-selector">
                Månad (ÅÅÅÅ-MM)
                <input type="text" value={month} maxLength="7" placeholder="2026-11" disabled={saving}
                  aria-invalid={!validMonth} onChange={(event) => setMonth(event.target.value)} />
              </label>
              {!validMonth && <p className="notice error" role="alert">Ange en giltig månad från 1900 i formatet ÅÅÅÅ-MM.</p>}
              {loading && <p role="status">Beräknar avgifter…</p>}
              {result && (
                <div className="table-scroll">
                  <table className="passage-table">
                    <thead><tr><th>Datum (ÅÅÅÅ-MM-DD hh:mm)</th><th>Ordinarie avgift</th><th aria-label="Åtgärder" /></tr></thead>
                    {result.days.map((day) => (
                      <tbody key={day.date}>
                        {day.passages.map((passage) => (
                          <tr key={passage.id}>
                            <td>{formatPassageTime(passage.passageTime)}</td>
                            <td>{passage.fee} kr</td>
                            <td className="actions">
                              <button type="button" className="text-button danger-text" disabled={loading}
                                onClick={() => deletePassage(passage.id)}>Ta bort</button>
                            </td>
                          </tr>
                        ))}
                        <tr className="daily-total"><th scope="row">Summa {day.date}</th><td>{day.totalFee} kr</td><td /></tr>
                      </tbody>
                    ))}
                    {result.days.length === 0 && (
                      <tbody><tr><td colSpan="3" className="empty-state">Inga passager för fordonet den här månaden.</td></tr></tbody>
                    )}
                  </table>
                </div>
              )}
            </>
          )}
        </section>
      )}
      {modalOpen && <PassageDialog saving={saving} error={modalError}
        onSave={addPassage} onCancel={() => setModalOpen(false)} />}
    </section>
  );
}

function PassageDialog({ saving, error, onSave, onCancel }) {
  const dialog = useRef(null);
  const [passageTime, setPassageTime] = useState(() => formatPassageTime(localDateTimeValue()));
  const [validationError, setValidationError] = useState('');

  useEffect(() => {
    dialog.current.showModal();
  }, []);

  return (
    <dialog ref={dialog} aria-labelledby="passage-dialog-title" onCancel={(event) => {
      event.preventDefault();
      if (!saving) onCancel();
    }}>
      <form className="passage-dialog" onSubmit={(event) => {
        event.preventDefault();
        let parsed;
        try {
          parsed = parsePassageTime(passageTime);
        } catch (validationFailure) {
          setValidationError(validationFailure.message);
          return;
        }
        setValidationError('');
        onSave(parsed);
      }}>
        <h3 id="passage-dialog-title">Lägg till passage</h3>
        <label>
          Datum och tid (ÅÅÅÅ-MM-DD hh:mm, svensk tid)
          <input type="text" value={passageTime} required autoFocus disabled={saving}
            maxLength="16" placeholder="2026-11-29 16:33" aria-describedby="passage-date-hint"
            aria-invalid={Boolean(validationError)}
            onChange={(event) => { setPassageTime(event.target.value); setValidationError(''); }} />
        </label>
        <p id="passage-date-hint" className="hint">Ange årtal från 1900 och framåt.</p>
        {validationError && <p className="notice error" role="alert">{validationError}</p>}
        {error && <p className="notice error" role="alert">{error}</p>}
        <div className="dialog-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={saving}>Avbryt</button>
          <button type="submit" disabled={saving}>{saving ? 'Sparar…' : 'OK'}</button>
        </div>
      </form>
    </dialog>
  );
}

function vehicleLabel(type) {
  return vehicleTypes.find(([value]) => value === type)?.[1] || type;
}

createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
);
