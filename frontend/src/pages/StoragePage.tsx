import { useState, useEffect, useCallback } from 'react';
import { fetchStoragePages, getStorageContentUrl } from '../api';
import type { StoragePage } from '../types';
import './StoragePage.css';

export function StoragePageViewer() {
  const [pages, setPages] = useState<StoragePage[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selected, setSelected] = useState<StoragePage | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const PAGE_SIZE = 30;

  useEffect(() => {
    const t = setTimeout(() => setDebouncedSearch(search), 400);
    return () => clearTimeout(t);
  }, [search]);

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await fetchStoragePages(debouncedSearch, page, PAGE_SIZE);
      setPages(data.items);
      setTotal(data.total);
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setLoading(false);
    }
  }, [debouncedSearch, page]);

  useEffect(() => {
    setPage(1);
  }, [debouncedSearch]);

  useEffect(() => {
    load();
  }, [load]);

  const totalPages = Math.ceil(total / PAGE_SIZE);

  return (
    <div className="storage">
      <div className="storage__list">
        <div className="storage__list-header">
          <input
            className="input storage__search"
            placeholder="Поиск по URL или заголовку..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <div className="storage__count">{total.toLocaleString()} страниц</div>
        </div>

        {error && <div className="error-box">{error}</div>}

        {loading && <div className="storage__loading">Загрузка...</div>}

        <div className="storage__items">
          {pages.map((p) => (
            <button
              key={p.id}
              className={`storage__item ${selected?.id === p.id ? 'storage__item--active' : ''}`}
              onClick={() => setSelected(p)}
            >
              <div className="storage__item-title">{p.title ?? p.sourceUrl}</div>
              <div className="storage__item-url">{p.sourceUrl}</div>
              <div className="storage__item-meta">
                <span>{p.domain}</span>
                <span>{p.wordCount.toLocaleString()} слов</span>
                <span>{new Date(p.crawledAt).toLocaleDateString()}</span>
              </div>
            </button>
          ))}
        </div>

        {totalPages > 1 && (
          <div className="storage__pagination">
            <button className="btn btn--sm" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>←</button>
            <span>{page} / {totalPages}</span>
            <button className="btn btn--sm" disabled={page >= totalPages} onClick={() => setPage(p => p + 1)}>→</button>
          </div>
        )}
      </div>

      <div className="storage__preview">
        {selected ? (
          <>
            <div className="storage__preview-header">
              <div className="storage__preview-title">{selected.title ?? 'Без заголовка'}</div>
              <a
                href={selected.sourceUrl}
                target="_blank"
                rel="noreferrer"
                className="link storage__preview-link"
              >
                {selected.sourceUrl}
              </a>
            </div>
            <iframe
              key={selected.htmlStorageKey}
              className="storage__iframe"
              src={getStorageContentUrl(selected.htmlStorageKey)}
              sandbox="allow-same-origin"
              title={selected.title ?? selected.sourceUrl}
            />
          </>
        ) : (
          <div className="storage__empty">
            <div className="empty__icon">⬡</div>
            <div className="empty__title">Выбери страницу</div>
            <div className="empty__sub">Кликни на страницу слева чтобы увидеть HTML</div>
          </div>
        )}
      </div>
    </div>
  );
}
