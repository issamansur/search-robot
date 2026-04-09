import type { CrawlTreeNode, DomainInfo, QueueInfo, StoragePageList } from './types';

const BASE = '/api/crawl-tree';
const QUEUES_BASE = '/api/queues';

export async function fetchTree(rootUrl: string, maxDepth: number): Promise<CrawlTreeNode> {
  const res = await fetch(`${BASE}?rootUrl=${encodeURIComponent(rootUrl)}&maxDepth=${maxDepth}`);
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}

export async function fetchRoots(): Promise<string[]> {
  const res = await fetch(`${BASE}/roots`);
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}

export async function fetchDomains(maxDepth = 5, topN?: number): Promise<DomainInfo[]> {
  const params = new URLSearchParams({ maxDepth: String(maxDepth) });
  if (topN !== undefined) params.set('topN', String(topN));
  const res = await fetch(`${BASE}/domains?${params}`);
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}

export async function fetchStoragePages(search = '', page = 1, pageSize = 30): Promise<StoragePageList> {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (search) params.set('search', search);
  const res = await fetch(`/api/storage/pages?${params}`);
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}

export function getStorageContentUrl(key: string): string {
  return `/api/storage/content?key=${encodeURIComponent(key)}`;
}

export async function fetchQueues(type = 'All'): Promise<QueueInfo[]> {
  const res = await fetch(`${QUEUES_BASE}?type=${type}`);
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}
