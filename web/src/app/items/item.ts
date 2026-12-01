export type ItemCondition = 'Good' | 'NeedsRepair' | 'Retired';

export const CONDITION_LABELS: Record<ItemCondition, string> = {
  Good: 'Good',
  NeedsRepair: 'Needs repair',
  Retired: 'Retired',
};

export interface Item {
  id: number;
  assetTag: string;
  name: string;
  category: string;
  condition: ItemCondition;
  notes: string | null;
  archived: boolean;
  createdAt: string;
}

export interface CreateItemRequest {
  assetTag: string;
  name: string;
  category: string;
  condition: ItemCondition;
  notes: string | null;
}

/** RFC 7807 problem details as the API returns them (FR-10). */
export interface Problem {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
