import { createContext, useContext, useMemo, useReducer } from 'react'
import type { ReactNode } from 'react'

export interface CartItem {
  medicationId: number
  name: string
  code: string
  stockQuantity: number
  quantity: number
}

interface CartState {
  items: CartItem[]
}

type CartAction =
  | { type: 'ADD_ITEM'; payload: Omit<CartItem, 'quantity'> }
  | { type: 'INCREASE'; medicationId: number }
  | { type: 'DECREASE'; medicationId: number }
  | { type: 'REMOVE'; medicationId: number }
  | { type: 'CLEAR' }

interface CartContextValue {
  items: CartItem[]
  totalQuantity: number
  addItem: (item: Omit<CartItem, 'quantity'>) => void
  increaseQuantity: (medicationId: number) => void
  decreaseQuantity: (medicationId: number) => void
  removeItem: (medicationId: number) => void
  clearCart: () => void
}

const CartContext = createContext<CartContextValue | undefined>(undefined)

function cartReducer(state: CartState, action: CartAction): CartState {
  switch (action.type) {
    case 'ADD_ITEM': {
      const existing = state.items.find((item) => item.medicationId === action.payload.medicationId)
      if (existing) {
        return {
          items: state.items.map((item) =>
            item.medicationId === action.payload.medicationId
              ? {
                  ...item,
                  stockQuantity: action.payload.stockQuantity,
                  quantity: Math.min(item.quantity + 1, action.payload.stockQuantity),
                }
              : item,
          ),
        }
      }

      if (action.payload.stockQuantity <= 0) {
        return state
      }

      return {
        items: [...state.items, { ...action.payload, quantity: 1 }],
      }
    }
    case 'INCREASE':
      return {
        items: state.items.map((item) =>
          item.medicationId === action.medicationId
            ? { ...item, quantity: Math.min(item.quantity + 1, item.stockQuantity) }
            : item,
        ),
      }
    case 'DECREASE':
      return {
        items: state.items
          .map((item) =>
            item.medicationId === action.medicationId ? { ...item, quantity: item.quantity - 1 } : item,
          )
          .filter((item) => item.quantity > 0),
      }
    case 'REMOVE':
      return { items: state.items.filter((item) => item.medicationId !== action.medicationId) }
    case 'CLEAR':
      return { items: [] }
    default:
      return state
  }
}

export function CartProvider({ children }: { children: ReactNode }) {
  const [state, dispatch] = useReducer(cartReducer, { items: [] })

  const value = useMemo<CartContextValue>(
    () => ({
      items: state.items,
      totalQuantity: state.items.reduce((sum, item) => sum + item.quantity, 0),
      addItem: (item) => dispatch({ type: 'ADD_ITEM', payload: item }),
      increaseQuantity: (medicationId) => dispatch({ type: 'INCREASE', medicationId }),
      decreaseQuantity: (medicationId) => dispatch({ type: 'DECREASE', medicationId }),
      removeItem: (medicationId) => dispatch({ type: 'REMOVE', medicationId }),
      clearCart: () => dispatch({ type: 'CLEAR' }),
    }),
    [state.items],
  )

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>
}

export function useCart() {
  const context = useContext(CartContext)
  if (!context) {
    throw new Error('useCart must be used within CartProvider')
  }
  return context
}
