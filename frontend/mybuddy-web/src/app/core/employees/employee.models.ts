export type EmploymentType = 'FullTime' | 'PartTime' | 'Contract' | 'Intern';
export type EmployeeStatus = 'Active' | 'OnLeave' | 'Inactive' | 'Terminated';

export interface EmployeeDto {
  id: string;
  employeeNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string | null;
  department: string;
  designation: string;
  managerId: string | null;
  managerName: string | null;
  employmentType: EmploymentType;
  status: EmployeeStatus;
  hireDate: string;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface EmployeeStatusHistory {
  previousStatus: EmployeeStatus | null;
  newStatus: EmployeeStatus;
  reason: string;
  changedAtUtc: string;
  changedBy: string;
}

export interface EmployeeDocument {
  id: string;
  fileName: string;
  contentType: string;
  length: number;
  uploadedAtUtc: string;
}

export interface EmployeeDetails {
  employee: EmployeeDto;
  statusHistory: EmployeeStatusHistory[];
  documents: EmployeeDocument[];
}

export interface EmployeePage {
  items: EmployeeDto[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface EmployeeInput {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string | null;
  department: string;
  designation: string;
  managerId: string | null;
  employmentType: EmploymentType;
  hireDate: string;
}
