import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { App } from './App.tsx'
import { toast } from 'sonner'
import { wakeDemoApi } from './lib/demoWake'

const registerSW = async () => {
  if ('serviceWorker' in navigator) {
    try {
      const registration = await navigator.serviceWorker.register('/sw.js', {
        scope: '/',
      })

      if (import.meta.env.DEV) console.log('✅ SW registered:', registration.scope)

      registration.addEventListener('updatefound', () => {
        const newWorker = registration.installing
        if (newWorker) {
          newWorker.addEventListener('statechange', () => {
            if (newWorker.state === 'installed' && navigator.serviceWorker.controller) {
              if (import.meta.env.DEV) console.log('📱 New content available, refresh to update.')
              
              toast('Nueva versión disponible', {
                description: 'Hay una nueva versión de la app. Haz clic para actualizar.',
                action: {
                  label: 'Actualizar',
                  onClick: () => window.location.reload()
                },
                duration: 10000
              })
            }
          })
        }
      })

      registration.addEventListener('controllerchange', () => {
        if (import.meta.env.DEV) console.log('🔄 Controller changed, reloading...')
        window.location.reload()
      })

    } catch (error) {
      if (import.meta.env.DEV) console.error('❌ SW registration failed:', error)
    }
  } else {
    if (import.meta.env.DEV) console.warn('⚠️ Service workers not supported')
  }
}

registerSW()
// Demo builds only: start the shared watcher that boots the sleeping free-plan API.
wakeDemoApi()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
