import { authFetch } from './http'

export type OrderStatus = 'Pending' | 'Delivered' | 'Cancelled'

export interface CreateOrderItemRequest {
  medicationId: number
  quantity: number
}

export interface CreateOrderRequest {
  items: CreateOrderItemRequest[]
}

export interface OrderSummary {
  id: number
  customerName: string
  status: OrderStatus
  createdAt: string
  deliveredAt: string | null
  cancelledAt: string | null
  totalItems: number
  totalQuantity: number
}

export interface OrderDetailsItem {
  medicationId: number
  name: string
  code: string
  quantity: number
}

export interface OrderDetails {
  id: number
  customerName: string
  status: OrderStatus
  createdAt: string
  deliveredAt: string | null
  cancelledAt: string | null
  cancelledReason: string | null
  items: OrderDetailsItem[]
}

export interface CancelOrderRequest {
  cancelledReason?: string | null
}

export interface StorageTopMedicationReportItem {
  medicationId: number
  name: string
  code: string
  totalQuantitySold: number
}

export interface StorageTodayReport {
  date: string
  deliveredOrdersCount: number
  deliveredItemsTotalQuantity: number
  topMedications: StorageTopMedicationReportItem[]
}

export function createOrder(payload: CreateOrderRequest) {
  return authFetch<OrderDetails>('/api/orders', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function fetchMyOrders() {
  return authFetch<OrderSummary[]>('/api/orders/my')
}

export function fetchOrderDetails(orderId: number) {
  return authFetch<OrderDetails>(`/api/orders/${orderId}`)
}

export function fetchPendingStorageOrders() {
  return authFetch<OrderSummary[]>('/api/storage/orders')
}

export function fetchStorageOrderDetails(orderId: number) {
  return authFetch<OrderDetails>(`/api/storage/orders/${orderId}`)
}

export function deliverStorageOrder(orderId: number) {
  return authFetch<OrderDetails>(`/api/storage/orders/${orderId}/deliver`, { method: 'POST' })
}

export function cancelStorageOrder(orderId: number, payload?: CancelOrderRequest) {
  return authFetch<OrderDetails>(`/api/storage/orders/${orderId}/cancel`, {
    method: 'POST',
    body: JSON.stringify(payload ?? {}),
  })
}

export function fetchStorageTodayReport() {
  return authFetch<StorageTodayReport>('/api/storage/reports/today')
}
