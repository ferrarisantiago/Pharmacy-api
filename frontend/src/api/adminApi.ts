import { authFetch, toQueryString } from './http'
import type { StorageTodayReport, StorageTopMedicationReportItem } from './ordersApi'

export type AdminRole = 'Pharmacist' | 'Storage' | 'Supervisor'

export interface AdminMedicationDto {
  id: number
  code: string
  name: string
  description: string
  indications: string
  imageUrl: string | null
  stockQuantity: number
  minimumStockLevel: number
  isDeleted: boolean
  supplierId: string | null
  supplierName: string | null
}

export interface AdminUpsertMedicationRequest {
  code: string
  name: string
  description: string
  indications: string
  imageUrl?: string | null
  stockQuantity: number
  minimumStockLevel: number
  supplierId?: string | null
}

export interface AdminUserDto {
  id: string
  email: string
  isActive: boolean
  roles: AdminRole[]
}

export interface AdminCreateUserRequest {
  email: string
  password: string
  role: AdminRole
}

export interface AdminRangeReport {
  from: string
  to: string
  deliveredOrdersCount: number
  deliveredItemsTotalQuantity: number
  topMedications: StorageTopMedicationReportItem[]
}

export type StockMovementType = 'Purchase' | 'Sale' | 'Adjustment' | 'Cancellation'

export interface MedicationStockMovementDto {
  id: string
  createdAt: string
  type: StockMovementType
  quantity: number
  createdByUser: string
  notes: string | null
}

export interface AdjustMedicationStockRequest {
  quantity: number
  notes?: string | null
}

export interface SupplierDto {
  id: string
  name: string
  contactPerson: string | null
  email: string | null
  phone: string | null
  isActive: boolean
  createdAt: string
}

export interface UpsertSupplierRequest {
  name: string
  contactPerson?: string | null
  email?: string | null
  phone?: string | null
}

export type PurchaseOrderStatus = 'Pending' | 'Received' | 'Cancelled'

export interface PurchaseOrderItemDto {
  id: string
  medicationId: number
  medicationCode: string
  medicationName: string
  quantity: number
}

export interface PurchaseOrderDto {
  id: string
  supplierId: string
  supplierName: string
  createdAt: string
  status: PurchaseOrderStatus
  createdByUser: string
  items: PurchaseOrderItemDto[]
}

export interface CreatePurchaseOrderItemRequest {
  medicationId: number
  quantity: number
}

export interface CreatePurchaseOrderRequest {
  supplierId: string
  items: CreatePurchaseOrderItemRequest[]
}

export function fetchAdminMedications(params: { query?: string; includeDeleted?: boolean }) {
  const query = toQueryString({
    query: params.query ?? '',
    includeDeleted: params.includeDeleted ? 'true' : undefined,
  })

  return authFetch<AdminMedicationDto[]>(`/api/admin/medications${query ? `?${query}` : ''}`)
}

export function createAdminMedication(payload: AdminUpsertMedicationRequest) {
  return authFetch<AdminMedicationDto>('/api/admin/medications', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateAdminMedication(id: number, payload: AdminUpsertMedicationRequest) {
  return authFetch<AdminMedicationDto>(`/api/admin/medications/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function softDeleteAdminMedication(id: number) {
  return authFetch<void>(`/api/admin/medications/${id}`, { method: 'DELETE' })
}

export function restoreAdminMedication(id: number) {
  return authFetch<AdminMedicationDto>(`/api/admin/medications/${id}/restore`, { method: 'POST' })
}

export function fetchMedicationMovements(id: number) {
  return authFetch<MedicationStockMovementDto[]>(`/api/medications/${id}/movements`)
}

export function adjustMedicationStock(id: number, payload: AdjustMedicationStockRequest) {
  return authFetch<{ medicationId: number; stockQuantity: number }>(`/api/medications/${id}/adjust`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function fetchAdminUsers() {
  return authFetch<AdminUserDto[]>('/api/admin/users')
}

export function createAdminUser(payload: AdminCreateUserRequest) {
  return authFetch<AdminUserDto>('/api/admin/users', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function changeAdminUserRole(userId: string, role: AdminRole) {
  return authFetch<AdminUserDto>(`/api/admin/users/${userId}/role`, {
    method: 'PUT',
    body: JSON.stringify({ role }),
  })
}

export function deactivateAdminUser(userId: string) {
  return authFetch<AdminUserDto>(`/api/admin/users/${userId}/deactivate`, { method: 'POST' })
}

export function activateAdminUser(userId: string) {
  return authFetch<AdminUserDto>(`/api/admin/users/${userId}/activate`, { method: 'POST' })
}

export function fetchSuppliers(params?: { includeInactive?: boolean }) {
  const query = toQueryString({ includeInactive: (params?.includeInactive ?? true) ? 'true' : 'false' })
  return authFetch<SupplierDto[]>(`/api/suppliers?${query}`)
}

export function createSupplier(payload: UpsertSupplierRequest) {
  return authFetch<SupplierDto>('/api/suppliers', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateSupplier(id: string, payload: UpsertSupplierRequest) {
  return authFetch<SupplierDto>(`/api/suppliers/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deleteSupplier(id: string) {
  return authFetch<void>(`/api/suppliers/${id}`, { method: 'DELETE' })
}

export function fetchPurchaseOrders() {
  return authFetch<PurchaseOrderDto[]>('/api/purchase-orders')
}

export function createPurchaseOrder(payload: CreatePurchaseOrderRequest) {
  return authFetch<PurchaseOrderDto>('/api/purchase-orders', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function receivePurchaseOrder(id: string) {
  return authFetch<PurchaseOrderDto>(`/api/purchase-orders/${id}/receive`, { method: 'PUT' })
}

export function cancelPurchaseOrderApi(id: string) {
  return authFetch<PurchaseOrderDto>(`/api/purchase-orders/${id}/cancel`, { method: 'PUT' })
}

export function fetchSupervisorTodayReport() {
  return authFetch<StorageTodayReport>('/api/storage/reports/today')
}

export function fetchAdminRangeReport(from: string, to: string) {
  const query = toQueryString({ from, to })
  return authFetch<AdminRangeReport>(`/api/admin/reports/range?${query}`)
}
