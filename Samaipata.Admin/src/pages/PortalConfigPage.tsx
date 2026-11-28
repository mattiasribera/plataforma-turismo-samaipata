import { useState } from 'react';
import { Layout } from '../components/Layout';
import { configService, type PortalConfig } from '../services/configService';
import { useConfig, useUpdateConfig } from '../hooks/queries/useConfig';
import { ImagePickerFromLibrary } from '../components/media/ImagePickerFromLibrary';
import { toast } from 'sonner';
import { Save, Loader2, Settings, Globe, Mail, Phone, MessageCircle, Eye, ExternalLink, CheckCircle, Image, X } from 'lucide-react';

type Tab = 'seo' | 'contact' | 'analytics' | 'home';

interface FormState {
  siteTitle: string;
  siteDescription: string;
  keywords: string;
  ogImage: string;
  twitterCard: string;
  googleAnalyticsId: string;
  metaPixelId: string;
  contactEmail: string;
  contactPhone: string;
  contactWhatsApp: string;
  footerCopyright: string;
  footerLinks: string;
  heroImage1Url: string;
  heroImage2Url: string;
  heroImage3Url: string;
}

function configToForm(c: PortalConfig): FormState {
  // Parse footerLinks: can be a string (JSON from API) or array (from TypeScript type)
  let footerLinksText = '';
  if (typeof c.footerLinks === 'string') {
    try {
      const parsed = JSON.parse(c.footerLinks);
      footerLinksText = Array.isArray(parsed) 
        ? parsed.map((l: { label?: string; url?: string }) => `${l.label ?? ''}|${l.url ?? ''}`).join('\n')
        : '';
    } catch {
      footerLinksText = '';
    }
  } else if (Array.isArray(c.footerLinks)) {
    footerLinksText = c.footerLinks.map((l: { label?: string; url?: string }) => `${l.label ?? ''}|${l.url ?? ''}`).join('\n');
  }

  return {
    siteTitle: c.seoTitulo ?? c.siteTitle ?? '',
    siteDescription: c.seoDescripcion ?? c.siteDescription ?? '',
    keywords: c.seoKeywords ?? c.keywords ?? '',
    ogImage: c.ogImage ?? '',
    twitterCard: c.twitterCard ?? 'summary_large_image',
    googleAnalyticsId: c.googleAnalyticsId ?? '',
    metaPixelId: c.metaPixelId ?? '',
    contactEmail: c.contactoEmail ?? c.contactEmail ?? '',
    contactPhone: c.contactoTelefono ?? c.contactPhone ?? '',
    contactWhatsApp: c.contactoWhatsApp ?? c.contactWhatsApp ?? '',
    footerCopyright: c.footerCopyright ?? '',
    footerLinks: footerLinksText,
    heroImage1Url: c.heroImage1Url ?? '',
    heroImage2Url: c.heroImage2Url ?? '',
    heroImage3Url: c.heroImage3Url ?? '',
  };
}

const TABS: { id: Tab; label: string; icon: React.ElementType }[] = [
  { id: 'seo', label: 'SEO', icon: Globe },
  { id: 'home', label: 'Home', icon: Image },
  { id: 'contact', label: 'Contacto', icon: MessageCircle },
  { id: 'analytics', label: 'Analytics', icon: Eye },
];

function FormField({
  label,
  children,
  hint,
}: {
  label: string;
  children: React.ReactNode;
  hint?: string;
}) {
  return (
    <div>
      <label className="block text-sm font-semibold text-slate-300 mb-1.5">{label}</label>
      {children}
      {hint && <p className="text-xs text-slate-500 mt-1">{hint}</p>}
    </div>
  );
}

function TextInput(props: React.InputHTMLAttributes<HTMLInputElement> & { value: string }) {
  const { value, ...rest } = props;
  return (
    <input
      {...rest}
      value={value}
      className="w-full px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm text-slate-200 
        placeholder:text-slate-600 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500/20"
    />
  );
}

export function PortalConfigPage() {
  const { data: config, isLoading: loading, isError } = useConfig();
  const updateConfig = useUpdateConfig();
  const [form, setForm] = useState<FormState | null>(() => null);
  const [activeTab, setActiveTab] = useState<Tab>('seo');
  const [saved, setSaved] = useState(false);

  if (config && !form) {
    setForm(configToForm(config));
  }

  function set(field: keyof FormState, value: string) {
    setForm(f => f ? { ...f, [field]: value } : f);
    setSaved(false);
  }

  function handleImageSelect(field: 'heroImage1Url' | 'heroImage2Url', url: string, _publicId: string) {
    set(field, url);
  }

  async function handleSave() {
    if (!form) return;

    // Validate MetaPixel ID is numeric
    if (form.metaPixelId && isNaN(Number(form.metaPixelId))) {
      toast.error('Meta Pixel ID inválido', { description: 'Debe ser un número.' });
      return;
    }

    // Validate footer links format (label|URL per line)
    if (form.footerLinks) {
      const lines = form.footerLinks.split('\n').filter(l => l.trim());
      for (const line of lines) {
        const parts = line.split('|');
        if (parts.length !== 2 || !parts[1].trim().startsWith('http')) {
          toast.error('Footer links inválido', { description: 'Cada línea debe ser: etiqueta|https://url' });
          return;
        }
      }
    }

    try {
      const footerLinksArray = form.footerLinks.split('\n').filter(l => l.trim()).map(line => {
        const [label, ...urlParts] = line.split('|');
        return { label: label.trim(), url: urlParts.join('|').trim() };
      });

      const submitData: Record<string, unknown> = {
        seoTitulo: form.siteTitle,
        seoDescripcion: form.siteDescription,
        seoKeywords: form.keywords,
        ogImage: form.ogImage,
        twitterCard: form.twitterCard,
        googleAnalyticsId: form.googleAnalyticsId,
        metaPixelId: form.metaPixelId,
        contactoEmail: form.contactEmail,
        contactoTelefono: form.contactPhone,
        contactoWhatsApp: form.contactWhatsApp,
        footerCopyright: form.footerCopyright,
        footerLinks: JSON.stringify(footerLinksArray),
        heroImage1Url: form.heroImage1Url || null,
        heroImage2Url: form.heroImage2Url || null,
        heroImage3Url: form.heroImage3Url || null,
      };

      localStorage.setItem('sai_portal_draft', JSON.stringify(submitData));
      await updateConfig.mutateAsync(submitData);
      localStorage.removeItem('sai_portal_draft');
      setSaved(true);
      setTimeout(() => setSaved(false), 3000);
      toast.success('Configuración guardada');
    } catch (err: unknown) {
      const errMsg = err instanceof Error ? err.message : String(err);
      toast.error('Error al guardar. Tus datos están en un borrador.', { description: errMsg });
    }
  }

  if (loading) {
    return (
      <Layout>
        <div className="flex items-center justify-center py-20">
          <Loader2 className="w-8 h-8 animate-spin text-emerald-500" />
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-3xl mx-auto space-y-6">
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-3">
              <Settings className="w-6 h-6 text-emerald-400" />
              Configuración del Portal
            </h1>
            <p className="text-sm text-slate-400 mt-1">
              Edita el SEO, contacto y analytics del sitio sin tocar código
            </p>
          </div>
          <button
            onClick={handleSave}
            disabled={updateConfig.isPending || !form}
            className="flex items-center gap-2 px-5 py-2.5 bg-emerald-600 hover:bg-emerald-500 
              disabled:opacity-50 text-white text-sm font-bold rounded-xl transition-all shadow-lg shadow-emerald-500/20"
          >
            {updateConfig.isPending ? (
              <><Loader2 className="w-4 h-4 animate-spin" />Guardando...</>
            ) : saved ? (
              <><CheckCircle className="w-4 h-4" />¡Guardado!</>
            ) : (
              <><Save className="w-4 h-4" />Guardar Cambios</>
            )}
          </button>
        </div>

        {/* Tabs */}
        <div className="flex items-center gap-1 bg-slate-800/50 border border-slate-700 rounded-xl p-1">
          {TABS.map(tab => {
            const Icon = tab.icon;
            return (
              <button
                key={tab.id}
                onClick={() => setActiveTab(tab.id)}
                className={`flex-1 flex items-center justify-center gap-2 py-2.5 rounded-lg text-sm font-medium transition-all
                  ${activeTab === tab.id
                    ? 'bg-emerald-500 text-white shadow'
                    : 'text-slate-400 hover:text-slate-200 hover:bg-slate-700'
                  }`}
              >
                <Icon className="w-4 h-4" />
                {tab.label}
              </button>
            );
          })}
        </div>

        {!form ? (
          <div className="flex items-center justify-center py-20">
            <Loader2 className="w-8 h-8 animate-spin text-emerald-500" />
          </div>
        ) : (
          <>
            {/* SEO Tab */}
            {activeTab === 'seo' && (
              <div className="space-y-6">
                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <Globe className="w-5 h-5 text-emerald-400" />
                    Optimización para Buscadores
                  </h2>

                  <FormField label="Título del sitio" hint="Aparece en la pestaña del navegador y en resultados de búsqueda (máx. 60 caracteres)">
                    <TextInput
                      value={form.siteTitle}
                      onChange={e => set('siteTitle', e.target.value)}
                      placeholder="Descubra Samaipata — Turismo rural en Bolivia"
                      maxLength={60}
                    />
                    <p className="text-[10px] text-slate-600 mt-1">{form.siteTitle.length}/60</p>
                  </FormField>

                  <FormField label="Meta descripción" hint="Resumen que aparece debajo del título en Google (máx. 160 caracteres)">
                    <textarea
                      value={form.siteDescription}
                      onChange={e => set('siteDescription', e.target.value)}
                      placeholder="Samaipata Travel: guías de viajes, mapas interactivos y alertas en tiempo real para planificar tu visita a Samaipata, Bolivia."
                      maxLength={160}
                      rows={3}
                      className="w-full px-3 py-2.5 bg-slate-900 border border-slate-700 rounded-lg text-sm text-slate-200 
                        placeholder:text-slate-600 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500/20 resize-none"
                    />
                    <p className="text-[10px] text-slate-600 mt-1">{form.siteDescription.length}/160</p>
                  </FormField>

                  <FormField label="Keywords" hint="Separadas por comas">
                    <TextInput
                      value={form.keywords}
                      onChange={e => set('keywords', e.target.value)}
                      placeholder="samaipata, turismo bolivia, ruta santa cruz samaipata, atractivos turísticos"
                    />
                  </FormField>

                  <FormField label="Open Graph Image" hint="URL de la imagen que aparece al compartir en redes sociales (1200×630 recomendado)">
                    <TextInput
                      value={form.ogImage}
                      onChange={e => set('ogImage', e.target.value)}
                      placeholder="https://res.cloudinary.com/tu-cloudinary/image/upload/v123/og-samaipata.jpg"
                    />
                  </FormField>

                  <FormField label="Twitter Card">
                    <select
                      value={form.twitterCard}
                      onChange={e => set('twitterCard', e.target.value)}
                      className="w-full px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm text-slate-200 focus:outline-none focus:border-emerald-500"
                    >
                      <option value="summary">Summary</option>
                      <option value="summary_large_image">Summary Large Image</option>
                    </select>
                  </FormField>
                </div>

                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <ExternalLink className="w-5 h-5 text-amber-400" />
                    Preview Open Graph
                  </h2>
                  {form.siteTitle && (
                    <div className="bg-slate-900 border border-slate-700 rounded-xl p-4 space-y-2">
                      <div className="aspect-video bg-slate-800 rounded-lg flex items-center justify-center">
                        {form.ogImage ? (
                          <img src={form.ogImage} alt="OG Preview" className="w-full h-full object-cover rounded-lg" />
                        ) : (
                          <span className="text-slate-500 text-sm">OG Image</span>
                        )}
                      </div>
                      <p className="text-slate-500 text-[10px] uppercase tracking-wider font-semibold truncate">
                        samaipata.travel
                      </p>
                      <p className="text-slate-100 font-bold text-sm truncate">{form.siteTitle || 'Título del sitio'}</p>
                      <p className="text-slate-400 text-xs line-clamp-2">{form.siteDescription || 'Descripción del sitio...'}</p>
                    </div>
                  )}
                </div>
              </div>
            )}

            {/* Contact Tab */}
            {activeTab === 'contact' && (
              <div className="space-y-6">
                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <Mail className="w-5 h-5 text-emerald-400" />
                    Información de Contacto
                  </h2>

                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-5">
                    <FormField label="Email de contacto">
                      <TextInput
                        value={form.contactEmail}
                        onChange={e => set('contactEmail', e.target.value)}
                        placeholder="hola@samaipata.travel"
                        type="email"
                      />
                    </FormField>

                    <FormField label="Teléfono">
                      <TextInput
                        value={form.contactPhone}
                        onChange={e => set('contactPhone', e.target.value)}
                        placeholder="+591 700 00000"
                        type="tel"
                      />
                    </FormField>
                  </div>

                  <FormField label="WhatsApp" hint="Número con código de país, sin + ni espacios">
                    <TextInput
                      value={form.contactWhatsApp}
                      onChange={e => set('contactWhatsApp', e.target.value)}
                      placeholder="59170000000"
                    />
                    {form.contactWhatsApp && (
                      <a
                        href={`https://wa.me/${form.contactWhatsApp}`}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="inline-flex items-center gap-1 text-xs text-emerald-400 hover:text-emerald-300 mt-1"
                      >
                        Probar link <ExternalLink className="w-3 h-3" />
                      </a>
                    )}
                  </FormField>
                </div>

                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <Phone className="w-5 h-5 text-amber-400" />
                    Footer
                  </h2>

                  <FormField label="Texto de Copyright">
                    <TextInput
                      value={form.footerCopyright}
                      onChange={e => set('footerCopyright', e.target.value)}
                      placeholder="© 2026 Samaipata Travel. Todos los derechos reservados."
                    />
                  </FormField>

                  <FormField label="Links del footer" hint="Un link por línea: nombre|url. Ej: Sobre nosotros|https://...">
                    <textarea
                      value={form.footerLinks}
                      onChange={e => set('footerLinks', e.target.value)}
                      rows={5}
                      placeholder={"Términos|/terminos\nPrivacidad|/privacidad\nContacto|/contacto"}
                      className="w-full px-3 py-2.5 bg-slate-900 border border-slate-700 rounded-lg text-sm text-slate-200 
                        placeholder:text-slate-600 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500/20 font-mono resize-none"
                    />
                  </FormField>
                </div>
              </div>
            )}

            {/* Analytics Tab */}
            {activeTab === 'analytics' && (
              <div className="space-y-6">
                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <Eye className="w-5 h-5 text-blue-400" />
                    Analytics y Pixel
                  </h2>

                  <FormField label="Google Analytics ID" hint="Ej: G-XXXXXXXXXX">
                    <TextInput
                      value={form.googleAnalyticsId}
                      onChange={e => set('googleAnalyticsId', e.target.value)}
                      placeholder="G-ABC123456"
                    />
                  </FormField>

                  <FormField label="Meta Pixel ID" hint="Para tracking de conversiones en Facebook/Instagram">
                    <TextInput
                      value={form.metaPixelId}
                      onChange={e => set('metaPixelId', e.target.value)}
                      placeholder="1234567890"
                    />
                  </FormField>

                  <div className="p-4 bg-blue-500/10 border border-blue-500/20 rounded-xl">
                    <p className="text-sm text-blue-300">
                      Los IDs de Analytics y Meta Pixel se usan en el portal público para trackear visitas y conversiones.
                      Los cambios se reflejan en el próximo build de Vercel.
                    </p>
                  </div>
                </div>
              </div>
            )}

            {/* Home Tab */}
            {activeTab === 'home' && (
              <div className="space-y-6">
                <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6 space-y-5">
                  <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                    <Image className="w-5 h-5 text-emerald-400" />
                    Imágenes del Home
                  </h2>
                  <p className="text-sm text-slate-400">
                    Selecciona las imágenes principales que aparecen en la página de inicio del portal.
                  </p>

                   {/* Hero Image 1 */}
                   <FormField label="Hero Imagen 1" hint="Imagen principal (recomendado: 1920x1080)">
                     <div className="space-y-3">
                       {form?.heroImage1Url && (
                         <>
                           <p className="text-xs text-slate-500">Vista previa:</p>
                           <div className="relative w-full h-48 bg-slate-900 rounded-lg overflow-hidden border border-slate-700 shadow-md">
                             <img src={form.heroImage1Url} alt="Hero 1" className="h-48 w-full object-cover rounded-md shadow-md" />
                             <button
                               onClick={() => set('heroImage1Url', '')}
                               className="absolute top-2 right-2 p-1 bg-red-500/80 hover:bg-red-500 rounded-lg"
                             >
                               <X className="w-4 h-4 text-white" />
                             </button>
                           </div>
                         </>
                       )}
                       {!form?.heroImage1Url && (
                         <p className="text-sm text-slate-500 italic">No hay imagen configurada</p>
                       )}
                        <ImagePickerFromLibrary
                          onSelect={(url, publicId) => handleImageSelect('heroImage1Url', url, publicId)}
                          currentUrl={form?.heroImage1Url}
                          folder="samaipata/home"
                        />
                     </div>
                   </FormField>

                   {/* Hero Image 2 */}
                   <FormField label="Hero Imagen 2" hint="Imagen secundaria (recomendado: 1920x1080)">
                     <div className="space-y-3">
                       {form?.heroImage2Url && (
                         <>
                           <p className="text-xs text-slate-500">Vista previa:</p>
                           <div className="relative w-full h-48 bg-slate-900 rounded-lg overflow-hidden border border-slate-700 shadow-md">
                             <img src={form.heroImage2Url} alt="Hero 2" className="h-48 w-full object-cover rounded-md shadow-md" />
                             <button
                               onClick={() => set('heroImage2Url', '')}
                               className="absolute top-2 right-2 p-1 bg-red-500/80 hover:bg-red-500 rounded-lg"
                             >
                               <X className="w-4 h-4 text-white" />
                             </button>
                           </div>
                         </>
                       )}
                       {!form?.heroImage2Url && (
                         <p className="text-sm text-slate-500 italic">No hay imagen configurada</p>
                       )}
                        <ImagePickerFromLibrary
                          onSelect={(url, publicId) => handleImageSelect('heroImage2Url', url, publicId)}
                          currentUrl={form?.heroImage2Url}
                          folder="samaipata/home"
                        />
                     </div>
                   </FormField>

                   {/* Hero Image 3 */}
                   <FormField label="Hero Imagen 3" hint="Imagen inline del título (recomendado: 800x500)">
                     <div className="space-y-3">
                       {form?.heroImage3Url && (
                         <>
                           <p className="text-xs text-slate-500">Vista previa:</p>
                           <div className="relative w-full h-48 bg-slate-900 rounded-lg overflow-hidden border border-slate-700 shadow-md">
                             <img src={form.heroImage3Url} alt="Hero 3" className="h-48 w-full object-cover rounded-md shadow-md" />
                             <button
                               onClick={() => set('heroImage3Url', '')}
                               className="absolute top-2 right-2 p-1 bg-red-500/80 hover:bg-red-500 rounded-lg"
                             >
                               <X className="w-4 h-4 text-white" />
                             </button>
                           </div>
                         </>
                       )}
                       {!form?.heroImage3Url && (
                         <p className="text-sm text-slate-500 italic">No hay imagen configurada</p>
                       )}
                       <ImagePickerFromLibrary
                         onSelect={(url, publicId) => handleImageSelect('heroImage3Url', url, publicId)}
                         currentUrl={form?.heroImage3Url}
                         folder="samaipata/home"
                       />
                     </div>
                   </FormField>
                </div>
              </div>
            )}
          </>
        )}

        {config?.updatedAt && (
          <p className="text-center text-[10px] text-slate-600">
            Última actualización: {new Date(config.updatedAt).toLocaleString('es-BO')}
            {config.actualizadoPor && ` por ${config.actualizadoPor}`}
          </p>
        )}
      </div>
    </Layout>
  );
}
