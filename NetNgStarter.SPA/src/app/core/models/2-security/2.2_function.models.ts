export interface FunctionCatalogItem {
  functionId: number;
  parentFunctionId: number | null;
  functionCode: string;
  nameVi: string;
  nameEn: string;
  functionType: 'ADMIN' | 'FEATURE' | 'MODULE';
  route: string | null;
  icon: string | null;
  displayOrder: number;
  isSystemFunction: boolean;
  isActive: boolean;
}

export interface FunctionWriteRequest {
  functionCode: string;
  parentFunctionId: number | null;
  nameVi: string;
  nameEn: string;
  functionType: FunctionCatalogItem['functionType'];
  route: string | null;
  icon: string | null;
  displayOrder: number;
  isActive: boolean;
}
