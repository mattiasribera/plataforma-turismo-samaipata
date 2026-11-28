import { create } from 'zustand';

interface Notification {
  id: string;
  type: 'success' | 'error' | 'info' | 'warning';
  message: string;
}

interface UIState {
  isLoading: boolean;
  globalError: string | null;
  notifications: Notification[];
  addNotification: (notification: Omit<Notification, 'id'>) => void;
  removeNotification: (id: string) => void;
  setLoading: (loading: boolean) => void;
  setError: (error: string | null) => void;
  clearError: () => void;
}

let notificationId = 0;

export const useUIStore = create<UIState>((set) => ({
  isLoading: false,
  globalError: null,
  notifications: [],
  
  setLoading: (loading) => set({ isLoading: loading }),
  
  setError: (error) => set({ globalError: error }),
  clearError: () => set({ globalError: null }),
  
  addNotification: (notification) => {
    const id = `notification-${++notificationId}`;
    set((state) => ({
      notifications: [...state.notifications, { ...notification, id }]
    }));
  },
  
  removeNotification: (id) => {
    set((state) => ({
      notifications: state.notifications.filter((n) => n.id !== id)
    }));
  },
}));
