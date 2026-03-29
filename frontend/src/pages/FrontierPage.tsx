import { useState, useEffect, useRef } from 'react';
import { fetchQueues } from '../api';
import type { QueueInfo } from '../types';
import './FrontierPage.css';

type QueueType = 'All' | 'BeforePriority' | 'Priority' | 'BetweenPriorityAndPoliteness' | 'Politeness' | 'AfterPoliteness';

const QUEUE_TYPES: { key: QueueType; label: string; color: string }[] = [
  { key: 'All',                         label: 'Все',           color: '#6366f1' },
  { key: 'BeforePriority',              label: 'До приоритета', color: '#94a3b8' },
  { key: 'Priority',                    label: 'Приоритет',     color: '#3b82f6' },
  { key: 'BetweenPriorityAndPoliteness',label: 'Между',         color: '#8b5cf6' },
  { key: 'Politeness',                  label: 'Вежливость',    color: '#10b981' },
  { key: 'AfterPoliteness',             label: 'После',         color: '#f59e0b' },
];

function QueueCard({ q, color }: { q: QueueInfo; color: string }) {
  const total = q.messages || 0;
  const readyPct = total > 0 ? Math.round((q.messagesReady / total) * 100) : 0;
  const unackPct = total > 0 ? Math.round((q.messagesUnacknowledged / total) * 100) : 0;

  return (
    <div className="queue-card">
      <div className="queue-card__dot" style={{ background: color }} />
      <div className="queue-card__name" title={q.name}>{q.name}</div>

      <div className="queue-card__count">{total.toLocaleString()}</div>
      <div className="queue-card__label">сообщений</div>

      <div className="queue-card__bar">
        <div className="queue-card__bar-ready" style={{ width: readyPct + '%', background: color }} />
        <div className="queue-card__bar-unack" style={{ width: unackPct + '%' }} />
      </div>

      <div className="queue-card__meta">
        <span className="queue-card__meta-item">
          <span className="ready-dot" />
          {q.messagesReady} готово
        </span>
        <span className="queue-card__meta-item">
          <span className="unack-dot" />
          {q.messagesUnacknowledged} в обработке
        </span>
        <span className="queue-card__meta-item consumers">
          👤 {q.consumers}
        </span>
      </div>

      <div className={`queue-card__state queue-card__state--${q.state}`}>
        {q.state}
      </div>
    </div>
  );
}

export function FrontierPage() {
  const [queues, setQueues] = useState<QueueInfo[]>([]);
  const [activeType, setActiveType] = useState<QueueType>('All');
  const [pollSec, setPollSec] = useState(5);
  const [isPolling, setIsPolling] = useState(false);
  const [error, setError] = useState('');
  const [lastUpdate, setLastUpdate] = useState('');
  const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);

  const refresh = async (type: QueueType) => {
    try {
      setError('');
      const data = await fetchQueues(type);
      setQueues(data);
      setLastUpdate(new Date().toLocaleTimeString());
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  };

  const switchType = (t: QueueType) => {
    setActiveType(t);
    refresh(t);
  };

  const start = () => {
    setIsPolling(true);
    refresh(activeType);
    timerRef.current = setInterval(() => refresh(activeType), pollSec * 1000);
  };

  const stop = () => {
    setIsPolling(false);
    if (timerRef.current) { clearInterval(timerRef.current); timerRef.current = null; }
  };

  useEffect(() => {
    if (isPolling) {
      stop();
      start();
    }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeType, pollSec]);

  useEffect(() => () => { if (timerRef.current) clearInterval(timerRef.current); }, []);

  const activeColor = QUEUE_TYPES.find(t => t.key === activeType)?.color ?? '#6366f1';
  const totalMessages = queues.reduce((s, q) => s + q.messages, 0);

  return (
    <div className="frontier">
      {/* header */}
      <div className="frontier__header">
        <div>
          <div className="frontier__title">Граница сканирования</div>
          {lastUpdate && <div className="frontier__sub">Обновлено: {lastUpdate}</div>}
        </div>
        <div className="frontier__controls">
          <input
            className="input input--sm"
            type="number" min={1} max={120}
            value={pollSec}
            onChange={(e) => setPollSec(+e.target.value)}
            title="Интервал обновления (с)"
          />
          <button
            className={`btn ${isPolling ? 'btn--stop' : 'btn--start'}`}
            onClick={isPolling ? stop : start}
          >
            {isPolling ? '⏸ Стоп' : '▶ Старт'}
            {isPolling && <span className="pulse" />}
          </button>
        </div>
      </div>

      {error && <div className="error-box">{error}</div>}

      {/* summary */}
      {queues.length > 0 && (
        <div className="frontier__summary">
          <div className="summary-card">
            <div className="summary-card__val">{queues.length}</div>
            <div className="summary-card__label">очередей</div>
          </div>
          <div className="summary-card">
            <div className="summary-card__val" style={{ color: activeColor }}>{totalMessages.toLocaleString()}</div>
            <div className="summary-card__label">сообщений</div>
          </div>
          <div className="summary-card">
            <div className="summary-card__val">{queues.reduce((s, q) => s + q.consumers, 0)}</div>
            <div className="summary-card__label">потребителей</div>
          </div>
        </div>
      )}

      {/* type filter */}
      <div className="frontier__types">
        {QUEUE_TYPES.map(t => (
          <button
            key={t.key}
            className={`type-btn ${activeType === t.key ? 'type-btn--active' : ''}`}
            style={activeType === t.key ? { borderColor: t.color, color: t.color } : {}}
            onClick={() => switchType(t.key)}
          >
            <span className="type-btn__dot" style={{ background: t.color }} />
            {t.label}
          </button>
        ))}
      </div>

      {/* queue grid */}
      {queues.length === 0 && !error ? (
        <div className="frontier__empty">
          <div className="empty__icon">⬡</div>
          <div className="empty__title">Нет данных</div>
          <div className="empty__sub">Нажми «Старт» или проверь подключение к RabbitMQ</div>
        </div>
      ) : (
        <div className="queue-grid">
          {queues.map(q => (
            <QueueCard key={q.name} q={q} color={activeColor} />
          ))}
        </div>
      )}
    </div>
  );
}
