export interface Loan {
  id: number;
  itemId: number;
  assetTag: string;
  itemName: string;
  borrowerId: number;
  borrowerName: string;
  department: string;
  checkedOutAt: string;
  dueAt: string;
  returnedAt: string | null;
  returnNote: string | null;
  overdue: boolean;
}

/** Overdue loans are also counted in `out`: the item is still out. */
export interface Dashboard {
  available: number;
  out: number;
  overdue: number;
}

export interface CheckOutRequest {
  itemId: number;
  borrowerId: number;
  dueAt: string;
}
