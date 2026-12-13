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

export interface CheckOutRequest {
  itemId: number;
  borrowerId: number;
  dueAt: string;
}
