import { useState, useEffect, useRef, useCallback, createContext, useContext } from 'react';
import { fetchQueues } from '../api';
import type { QueueInfo } from '../types';
import './FrontierPage.css';

// ── Stage definitions ──────────────────────────────────────────────

interface Stage {
  id: string;
  label: string;
  sublabel: string;
  color: string;
  multi: boolean;
  queues: QueueInfo[];
}

const STAGE_DEFS: Omit<Stage, 'queues'>[] = [
  { id: 'before',     label: 'Старт',      sublabel: 'before priority',  color: '#94a3b8', multi: false },
  { id: 'priority',   label: 'Приоритет',  sublabel: 'priority queues',  color: '#3b82f6', multi: true  },
  { id: 'between',    label: 'Переход',    sublabel: 'between stages',   color: '#8b5cf6', multi: false },
  { id: 'politeness', label: 'Вежливость', sublabel: 'domain queues',    color: '#10b981', multi: true  },
  { id: 'after',      label: 'Финиш',      sublabel: 'after politeness', color: '#f59e0b', multi: false },
  { id: 'parse',      label: 'Парсинг',    sublabel: 'parse queue',      color: '#ec4899', multi: false },
];

function groupIntoStages(queues: QueueInfo[]): Stage[] {
  const stages: Stage[] = STAGE_DEFS.map(d => ({ ...d, queues: [] }));
  for (const q of queues) {
    if      (q.name === 'BeforePriorityQueue')                   stages[0].queues.push(q);
    else if (q.name.startsWith('PriorityQueue_'))                stages[1].queues.push(q);
    else if (q.name === 'BetweenPriorityAndPolitenessQueue')     stages[2].queues.push(q);
    else if (q.name.startsWith('PolitenessQueue_') ||
             q.name.startsWith('DomainQueue_'))                  stages[3].queues.push(q);
    else if (q.name === 'AfterPolitenessQueue')                  stages[4].queues.push(q);
    else if (q.name === 'ParseQueue')                            stages[5].queues.push(q);
    else                                                         stages[0].queues.push(q);
  }

  stages[3].queues.sort((a, b) => b.messages - a.messages);

  return stages;
}

function shortName(name: string): string {
  return name
    .replace('BeforePriorityQueue', 'before')
    .replace('BetweenPriorityAndPolitenessQueue', 'between')
    .replace('AfterPolitenessQueue', 'after')
    .replace('ParseQueue', 'parse')
    .replace(/^PriorityQueue_/, 'priority #')
    .replace(/^PolitenessQueue_/, '')
    .replace(/^DomainQueue_/, '');
}

// ── Context ────────────────────────────────────────────────────────

interface FrontierCtx {
  queues: QueueInfo[];
  pollSec: number;
  setPollSec: (v: number) => void;
  isPolling: boolean;
  error: string;
  lastUpdate: string;
  start: () => void;
  stop: () => void;
}

const FrontierContext = createContext<FrontierCtx | null>(null);

const useFrontier = () => {
  const ctx = useContext(FrontierContext);
  if (!ctx) throw new Error('useFrontier must be used within FrontierProvider');
  return ctx;
};

// ── Provider ───────────────────────────────────────────────────────

export function FrontierProvider({ children }: { children: React.ReactNode }) {
  const [queues, setQueues]         = useState<QueueInfo[]>([]);
  const [pollSec, setPollSec]       = useState(1);
  const [isPolling, setIsPolling]   = useState(false);
  const [error, setError]           = useState('');
  const [lastUpdate, setLastUpdate] = useState('');
  const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);

  const refresh = useCallback(async () => {
    try {
      setError('');
      const data = await fetchQueues('All');
      setQueues(data);
      setLastUpdate(new Date().toLocaleTimeString());
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, []);

  const start = useCallback(() => {
    setIsPolling(true);
    refresh();
    timerRef.current = setInterval(refresh, pollSec * 1000);
  }, [pollSec, refresh]);

  const stop = useCallback(() => {
    setIsPolling(false);
    if (timerRef.current) { clearInterval(timerRef.current); timerRef.current = null; }
  }, []);

  useEffect(() => {
    if (!isPolling) return;
    if (timerRef.current) clearInterval(timerRef.current);
    timerRef.current = setInterval(refresh, pollSec * 1000);
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pollSec]);

  useEffect(() => () => { if (timerRef.current) clearInterval(timerRef.current); }, []);

  return (
    <FrontierContext.Provider value={{ queues, pollSec, setPollSec, isPolling, error, lastUpdate, start, stop }}>
      {children}
    </FrontierContext.Provider>
  );
}

// ── Sidebar ────────────────────────────────────────────────────────

export function FrontierSidebar() {
  const { queues, pollSec, setPollSec, isPolling, error, lastUpdate, start, stop } = useFrontier();

  const totalMsg     = queues.reduce((s, q) => s + q.messages, 0);
  const totalWorkers = queues.reduce((s, q) => s + q.consumers, 0);

  return (
    <>
      <div className="section">
        <label className="label">Polling (s)</label>
        <input
          className="input input--sm"
          type="number" min={1} max={120}
          value={pollSec}
          onChange={e => setPollSec(+e.target.value)}
        />
      </div>

      <button className={`btn ${isPolling ? 'btn--stop' : 'btn--start'}`} onClick={isPolling ? stop : start}>
        {isPolling ? '⏸ Остановить' : '▶ Запустить'}
        {isPolling && <span className="pulse" />}
      </button>

      {error && <div className="error-box">{error}</div>}

      {queues.length > 0 && (
        <div className="section stats">
          <div className="stat"><span>Очередей</span><strong>{queues.length}</strong></div>
          <div className="stat"><span>Сообщений</span><strong>{totalMsg.toLocaleString()}</strong></div>
          <div className="stat"><span>Воркеров</span><strong>{totalWorkers}</strong></div>
          {lastUpdate && <div className="stat"><span>Обновлено</span><strong className="val--time">{lastUpdate}</strong></div>}
        </div>
      )}
    </>
  );
}

// ── Detail card (expanded panel) ───────────────────────────────────

function DetailCard({ q, color }: { q: QueueInfo; color: string }) {
  const total    = q.messages || 0;
  const readyPct = total > 0 ? Math.round((q.messagesReady / total) * 100) : 0;
  const unackPct = total > 0 ? Math.round((q.messagesUnacknowledged / total) * 100) : 0;

  return (
    <div className="queue-card">
      <div className="queue-card__dot" style={{ background: color }} />
      <div className="queue-card__name" title={q.name}>{shortName(q.name)}</div>
      <div className="queue-card__count">{total.toLocaleString()}</div>
      <div className="queue-card__label">сообщений</div>
      <div className="queue-card__bar">
        <div className="queue-card__bar-ready" style={{ width: readyPct + '%', background: color }} />
        <div className="queue-card__bar-unack" style={{ width: unackPct + '%' }} />
      </div>
      <div className="queue-card__meta">
        <span className="queue-card__meta-item"><span className="ready-dot" />{q.messagesReady} готово</span>
        <span className="queue-card__meta-item"><span className="unack-dot" />{q.messagesUnacknowledged} в обработке</span>
        <span className="queue-card__meta-item consumers">👤 {q.consumers}</span>
      </div>
      <div className={`queue-card__state queue-card__state--${q.state}`}>{q.state}</div>
    </div>
  );
}

// ── Stage column ───────────────────────────────────────────────────

interface StageColProps {
  stage: Stage;
  isLast: boolean;
  dimArrow?: boolean;
  isExpanded: boolean;
  onToggle: () => void;
}

function StageCol({ stage, isLast, dimArrow, isExpanded, onToggle }: StageColProps) {
  const stageTotal  = stage.queues.reduce((s, q) => s + q.messages, 0);
  const isClickable = stage.multi && stage.queues.length > 0;

  return (
    <div className="pipe-col-wrap">
      <div
        className={`pipe-col ${isClickable ? 'pipe-col--expandable' : ''} ${isExpanded ? 'pipe-col--open' : ''}`}
        onClick={isClickable ? onToggle : undefined}
        title={isClickable ? (isExpanded ? 'Свернуть' : 'Развернуть очереди') : undefined}
      >
        <div className="pipe-col__head">
          <div className="pipe-col__dot" style={{ background: stage.color }} />
          <div className="pipe-col__head-text">
            <div className="pipe-col__label">{stage.label}</div>
            <div className="pipe-col__sub">{stage.sublabel}</div>
          </div>
          {isClickable && (
            <div className="pipe-col__chevron" style={{ color: stage.color }}>
              {isExpanded ? '▲' : '▼'}
            </div>
          )}
        </div>

        {stage.queues.length > 0 && (
          <div className="pipe-col__total" style={{ color: stage.color }}>
            {stageTotal.toLocaleString()}
            <span className="pipe-col__total-label">сообщ.</span>
          </div>
        )}

        {stage.multi ? (
          <div className="pipe-col__badge" style={{ borderColor: stage.color, color: stage.color }}>
            {stage.queues.length === 0
              ? 'нет очередей'
              : `${stage.queues.length} ${stage.queues.length === 1 ? 'очередь' : 'очередей'}`}
          </div>
        ) : (
          stage.queues.length === 0 && <div className="pipe-col__empty">нет очередей</div>
        )}
      </div>

      {!isLast && (
        <div className={`pipe-arrow ${dimArrow ? 'pipe-arrow--dim' : ''}`} aria-hidden>
          <div className="pipe-arrow__line" />
          <div className="pipe-arrow__head" />
        </div>
      )}
    </div>
  );
}

// ── Canvas ─────────────────────────────────────────────────────────

export function FrontierPage() {
  const { queues, error } = useFrontier();
  const [expandedId, setExpandedId] = useState<string | null>(null);

  const stages       = groupIntoStages(queues);
  const expandedStage = stages.find(s => s.id === expandedId) ?? null;
  const toggle = (id: string) => setExpandedId(prev => prev === id ? null : id);

  return (
    <div className="frontier">

      <div className="frontier__top">
        <div className="frontier__title">Граница сканирования</div>

        {error && <div className="error-box">{error}</div>}

        {queues.length === 0 && !error ? (
          <div className="frontier__empty">
            <div className="empty__icon">⬡</div>
            <div className="empty__title">Нет данных</div>
            <div className="empty__sub">Нажми «Запустить» или проверь подключение к RabbitMQ</div>
          </div>
        ) : (
          <div className="pipeline">
            {stages.map((stage, i) => (
              <StageCol
                key={stage.id}
                stage={stage}
                isLast={i === stages.length - 1}
                dimArrow={i === stages.length - 2}
                isExpanded={expandedId === stage.id}
                onToggle={() => toggle(stage.id)}
              />
            ))}
          </div>
        )}
      </div>

      {expandedStage && (
        <div className="stage-detail">
          <div className="stage-detail__header">
            <div className="stage-detail__dot" style={{ background: expandedStage.color }} />
            <div className="stage-detail__title" style={{ color: expandedStage.color }}>
              {expandedStage.label}
            </div>
            <div className="stage-detail__count">{expandedStage.queues.length} очередей</div>
            <button className="stage-detail__close" onClick={() => setExpandedId(null)}>✕</button>
          </div>
          <div className="queue-grid">
            {expandedStage.queues.map(q => (
              <DetailCard key={q.name} q={q} color={expandedStage.color} />
            ))}
          </div>
        </div>
      )}

    </div>
  );
}
