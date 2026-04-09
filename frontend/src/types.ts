export interface CrawlTreeNode {
  url: string;
  title: string | null;
  crawledAt: string;
  hasError: boolean;
  errorMessage: string | null;
  depth: number;
  children: CrawlTreeNode[];
}

export interface DomainInfo {
  domain: string;
  subdomains: string[];
  count: number;
  external: DomainInfo[];
}

export interface QueueInfo {
  name: string;
  messages: number;
  messagesReady: number;
  messagesUnacknowledged: number;
  consumers: number;
  state: string;
}

export interface StoragePage {
  id: string;
  sourceUrl: string;
  title: string | null;
  domain: string;
  crawledAt: string;
  wordCount: number;
  htmlStorageKey: string;
  hasError: boolean;
}

export interface StoragePageList {
  total: number;
  page: number;
  pageSize: number;
  items: StoragePage[];
}

export interface Stats {
  total: number;
  errors: number;
  maxDepth: number;
  lastUpdate: string;
}
