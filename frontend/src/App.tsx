import { useState, useEffect, useCallback, useRef } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  useNodesState,
  useEdgesState,
  useReactFlow,
  ReactFlowProvider,
  type Node,
  type Edge,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import { CrawlNode } from './components/CrawlNode';
import { DomainNode } from './components/DomainNode';
import { FrontierPage } from './pages/FrontierPage';
import { StoragePageViewer } from './pages/StoragePage';
import { fetchTree, fetchRoots, fetchDomains } from './api';
import { treeToFlow } from './utils/treeToFlow';
import { domainTreeToFlow } from './utils/domainTreeToFlow';
import type { CrawlTreeNode, DomainInfo, Stats } from './types';
import './App.css';

const nodeTypes = { crawlNode: CrawlNode, domainNode: DomainNode };

type Mode = 'domains' | 'tree' | 'frontier' | 'storage';

function countNodes(node: CrawlTreeNode): { total: number; errors: number; depth: number } {
  let total = 1, errors = node.hasError ? 1 : 0, depth = node.depth;
  for (const c of node.children) {
    const s = countNodes(c);
    total += s.total;
    errors += s.errors;
    depth = Math.max(depth, s.depth);
  }
  return { total, errors, depth };
}

function Graph() {
  const [nodes, setNodes, onNodesChange] = useNodesState<Node>([]);
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>([]);
  const { fitView } = useReactFlow();

  const [mode, setMode] = useState<Mode>('domains');
  const [rootUrl, setRootUrl] = useState('');
  const [rootsOptions, setRootsOptions] = useState<string[]>([]);
  const [maxDepth, setMaxDepth] = useState(5);
  const [topN, setTopN] = useState<number | undefined>(undefined);
  const [pollSec, setPollSec] = useState(5);
  const [isPolling, setIsPolling] = useState(false);
  const [error, setError] = useState('');
  const [selectedCrawl, setSelectedCrawl] = useState<CrawlTreeNode | null>(null);
  const [selectedDomain, setSelectedDomain] = useState<DomainInfo | null>(null);
  const [stats, setStats] = useState<Stats | null>(null);

  const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);
  const initialFitDone = useRef(false);

  useEffect(() => {
    fetchRoots().then(setRootsOptions).catch(() => {});
  }, []);

  const refresh = useCallback(async () => {
    setError('');
    try {
      if (mode === 'domains') {
        const domains = await fetchDomains(maxDepth, topN);
        const flow = domainTreeToFlow(domains);
        setNodes(flow.nodes);
        setEdges(flow.edges);
        const total = flow.nodes.length;
        setStats({ total, errors: 0, maxDepth, lastUpdate: new Date().toLocaleTimeString() });
      } else {
        if (!rootUrl) return;
        const tree = await fetchTree(rootUrl, maxDepth);
        const flow = treeToFlow(tree);
        setNodes(flow.nodes);
        setEdges(flow.edges);
        const s = countNodes(tree);
        setStats({ total: s.total, errors: s.errors, maxDepth: s.depth, lastUpdate: new Date().toLocaleTimeString() });
      }
      if (!initialFitDone.current) {
        setTimeout(() => fitView({ padding: 0.15, duration: 400 }), 50);
        initialFitDone.current = true;
      }
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, [mode, rootUrl, maxDepth, topN, setNodes, setEdges, fitView]);

  const start = useCallback(() => {
    if (mode === 'tree' && !rootUrl) { setError('Укажи root URL'); return; }
    initialFitDone.current = false;
    setIsPolling(true);
    refresh();
    timerRef.current = setInterval(refresh, pollSec * 1000);
  }, [mode, rootUrl, pollSec, refresh]);

  const stop = useCallback(() => {
    setIsPolling(false);
    if (timerRef.current) { clearInterval(timerRef.current); timerRef.current = null; }
  }, []);

  // restart polling when mode changes
  const switchMode = (m: Mode) => {
    stop();
    setMode(m);
    setNodes([]);
    setEdges([]);
    setStats(null);
    setSelectedCrawl(null);
    setSelectedDomain(null);
    setTopN(undefined);
    initialFitDone.current = false;
  };

  useEffect(() => () => { if (timerRef.current) clearInterval(timerRef.current); }, []);

  const progressPct = stats && stats.total
    ? Math.round(((stats.total - stats.errors) / stats.total) * 100)
    : 0;

  return (
    <div className="layout">
      <aside className="sidebar">
        <div className="logo">
          <span className="logo__icon">⬡</span>
          <span className="logo__text">SearchRobot</span>
        </div>

        {/* mode tabs */}
        <div className="tabs">
          <button className={`tab ${mode === 'domains' ? 'tab--active' : ''}`} onClick={() => switchMode('domains')}>
            Домены
          </button>
          <button className={`tab ${mode === 'tree' ? 'tab--active' : ''}`} onClick={() => switchMode('tree')}>
            Страницы
          </button>
          <button className={`tab ${mode === 'frontier' ? 'tab--active' : ''}`} onClick={() => switchMode('frontier')}>
            Граница
          </button>
          <button className={`tab ${mode === 'storage' ? 'tab--active' : ''}`} onClick={() => switchMode('storage')}>
            Контент
          </button>
        </div>

        {mode === 'tree' && (
          <div className="section">
            <label className="label">Root URL</label>
            {rootsOptions.length > 0 && (
              <select className="input" value={rootUrl} onChange={(e) => setRootUrl(e.target.value)}>
                <option value="">— выбери или введи —</option>
                {rootsOptions.map((r) => <option key={r} value={r}>{r}</option>)}
              </select>
            )}
            <input
              className="input"
              placeholder="https://example.com"
              value={rootUrl}
              onChange={(e) => setRootUrl(e.target.value)}
            />
          </div>
        )}

        {mode !== 'frontier' && mode !== 'storage' && (
          <>
            <div className="section section--row">
              <div>
                <label className="label">Max Depth</label>
                <input className="input input--sm" type="number" min={1} max={15} value={maxDepth}
                  onChange={(e) => setMaxDepth(+e.target.value)} />
              </div>
              {mode === 'domains' && (
                <div>
                  <label className="label">Top N</label>
                  <input
                    className="input input--sm"
                    type="number"
                    min={1}
                    placeholder="все"
                    value={topN ?? ''}
                    onChange={(e) => setTopN(e.target.value === '' ? undefined : +e.target.value)}
                  />
                </div>
              )}
              <div>
                <label className="label">Интервал (с)</label>
                <input className="input input--sm" type="number" min={1} max={120} value={pollSec}
                  onChange={(e) => setPollSec(+e.target.value)} />
              </div>
            </div>

            <button className={`btn ${isPolling ? 'btn--stop' : 'btn--start'}`} onClick={isPolling ? stop : start}>
              {isPolling ? '⏸ Остановить' : '▶ Запустить'}
              {isPolling && <span className="pulse" />}
            </button>
          </>
        )}

        {error && <div className="error-box">{error}</div>}

        {stats && (
          <div className="section stats">
            <div className="stat"><span>{mode === 'domains' ? 'Доменов' : 'Страниц'}</span><strong>{stats.total}</strong></div>
            {mode === 'tree' && (
              <div className="stat"><span>Ошибок</span><strong className="val--err">{stats.errors}</strong></div>
            )}
            <div className="stat"><span>Глубина</span><strong>{stats.maxDepth}</strong></div>
            <div className="stat"><span>Обновлено</span><strong className="val--time">{stats.lastUpdate}</strong></div>
            {mode === 'tree' && (
              <>
                <div className="progress-bar"><div className="progress-bar__fill" style={{ width: progressPct + '%' }} /></div>
                <div className="progress-label">{progressPct}% без ошибок</div>
              </>
            )}
          </div>
        )}

        {/* domain detail */}
        {mode === 'domains' && selectedDomain && (
          <div className="section node-detail">
            <div className="node-detail__header">Домен</div>
            <div className="node-detail__row"><span className="k">Домен</span><strong>{selectedDomain.domain}</strong></div>
            <div className="node-detail__row"><span className="k">Страниц</span><span>{selectedDomain.count}</span></div>
            <div className="node-detail__row"><span className="k">Внешних ссылок</span><span>{selectedDomain.external.length}</span></div>
            {selectedDomain.subdomains.length > 0 && (
              <div className="node-detail__row">
                <span className="k">Субдомены</span>
                <div className="sublist">
                  {selectedDomain.subdomains.map((s) => <span key={s} className="sub-tag">{s}</span>)}
                </div>
              </div>
            )}
          </div>
        )}

        {/* crawl page detail */}
        {mode === 'tree' && selectedCrawl && (
          <div className="section node-detail">
            <div className="node-detail__header">Страница</div>
            <div className="node-detail__row"><span className="k">URL</span>
              <a href={selectedCrawl.url} target="_blank" rel="noreferrer" className="link">{selectedCrawl.url}</a>
            </div>
            {selectedCrawl.title && <div className="node-detail__row"><span className="k">Title</span><span>{selectedCrawl.title}</span></div>}
            <div className="node-detail__row"><span className="k">Depth</span><span>{selectedCrawl.depth}</span></div>
            <div className="node-detail__row"><span className="k">Crawled</span><span>{new Date(selectedCrawl.crawledAt).toLocaleString()}</span></div>
            <div className="node-detail__row"><span className="k">Children</span><span>{selectedCrawl.children.length}</span></div>
            {selectedCrawl.hasError && <div className="err-msg">{selectedCrawl.errorMessage}</div>}
          </div>
        )}
      </aside>

      <main className="canvas">
        {mode === 'frontier' && <FrontierPage />}
        {mode === 'storage' && <StoragePageViewer />}
        {mode !== 'frontier' && mode !== 'storage' && <ReactFlow
          nodes={nodes}
          edges={edges}
          onNodesChange={onNodesChange}
          onEdgesChange={onEdgesChange}
          nodeTypes={nodeTypes}
          defaultEdgeOptions={{ type: 'smoothstep' }}
          onNodeClick={(_, node: Node) => {
            if (mode === 'domains') setSelectedDomain(node.data as unknown as DomainInfo);
            else setSelectedCrawl(node.data as unknown as CrawlTreeNode);
          }}
          fitView
        >
          <Background color="#1e293b" gap={24} />
          <Controls />
          <MiniMap
            nodeColor={(n) =>
              mode === 'tree' && (n.data as unknown as CrawlTreeNode).hasError ? '#ef4444' : '#6366f1'
            }
            maskColor="rgba(2,6,23,0.75)"
            zoomable
            pannable
          />
        </ReactFlow>}

        {mode !== 'frontier' && mode !== 'storage' && nodes.length === 0 && (
          <div className="empty">
            <div className="empty__icon">⬡</div>
            <div className="empty__title">Граф пустой</div>
            <div className="empty__sub">Нажми «Запустить»</div>
          </div>
        )}
      </main>
    </div>
  );
}

export default function App() {
  return (
    <ReactFlowProvider>
      <Graph />
    </ReactFlowProvider>
  );
}
