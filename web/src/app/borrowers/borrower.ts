export interface Borrower {
  id: number;
  name: string;
  department: string;
  contact: string | null;
  archived: boolean;
  createdAt: string;
}

export interface CreateBorrowerRequest {
  name: string;
  department: string;
  contact: string | null;
}
