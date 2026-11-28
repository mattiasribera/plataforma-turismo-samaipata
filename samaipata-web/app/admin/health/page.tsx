'use client';

import { useState, useEffect } from 'react';
import { AlertCircle, RefreshCw, Home, Mountain, ArrowRight } from 'lucide-react';
import Link from 'next/link';

interface RouteEntry {
    nombre: string;
    slug: string;
    type: string;
    isActive: boolean;
}

interface HealthData {
    totalAtractivos: number;
    totalServicios: number;
    databaseStatus: string;
    timestamp: string;
    routes: RouteEntry[];
}

export default function AdminHealthPage() {
    const [data, setData] = useState<HealthData | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const [isResetting, setIsResetting] = useState(false);

    const fetchHealth = async () => {
        setLoading(true);
        const apiBase = process.env.NEXT_PUBLIC_API_URL;
        const targetUrl = `${apiBase}/import/health`;
        
        try {
            const res = await fetch(targetUrl);
            if (!res.ok) throw new Error(`HTTP Error: ${res.status}`);
            const healthJson = await res.json();
            setData(healthJson);
            setError(null);
        } catch (err: unknown) {
            setError(err instanceof Error ? err.message : 'Error desconocido');
        } finally {
            setLoading(false);
        }
    };

    const handleNuclearReset = async () => {
        if (!confirm('ESTÁS SEGURO? Esto borrará TODA la base de datos y la recreará desde cero. Esta acción es irreversible.')) return;
        
        setIsResetting(true);
        try {
            const apiBase = process.env.NEXT_PUBLIC_API_URL;
            const res = await fetch(`${apiBase}/import/reset-nuclear`, { method: 'POST' });
            if (!res.ok) throw new Error('Error en el reinicio nuclear');
            alert('Reinicio nuclear completado con éxito.');
            fetchHealth();
        } catch (err: unknown) {
            alert('Error: ' + (err instanceof Error ? err.message : 'Error desconocido'));
        } finally {
            setIsResetting(false);
        }
    };

    useEffect(() => {
        fetchHealth();
    }, []);

    const getTypeIcon = (type: string) => {
        if (type === 'Atractivo') return <Mountain className="w-4 h-4 text-emerald-500" />;
        return <Home className="w-4 h-4 text-amber-500" />;
    };

    return (
        <div className="min-h-screen bg-stone-50 p-8 pt-24 font-sans">
            <div className="max-w-4xl mx-auto space-y-8">
                <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
                    <div>
                        <h1 className="text-4xl font-black text-stone-900 tracking-tighter uppercase italic">
                            System <span className="text-emerald-600">Health</span>
                        </h1>
                        <p className="text-stone-500 font-medium">Monitor de rutas y estado de sincronización</p>
                    </div>
                    
                    <div className="flex gap-4">
                        <button 
                            onClick={fetchHealth}
                            disabled={loading}
                            className="bg-white border-2 border-stone-200 p-2 rounded-xl hover:bg-stone-100 transition-colors shadow-sm"
                        >
                            <RefreshCw className={`w-5 h-5 text-stone-600 ${loading ? 'animate-spin' : ''}`} />
                        </button>
                        
                        <button 
                            onClick={handleNuclearReset}
                            disabled={isResetting}
                            className="bg-red-600 text-white px-6 py-2 rounded-xl font-bold text-sm uppercase tracking-widest hover:bg-red-700 transition-all shadow-lg hover:shadow-red-500/20 disabled:opacity-50"
                        >
                            {isResetting ? 'Explosionando...' : 'Nuclear Reset'}
                        </button>
                    </div>
                </div>

                {loading && !data ? (
                    <div className="h-64 flex items-center justify-center bg-white rounded-3xl border-2 border-stone-100 shadow-sm">
                        <div className="text-center space-y-4">
                            <div className="w-12 h-12 border-4 border-stone-200 border-t-emerald-600 rounded-full animate-spin mx-auto" />
                            <p className="text-stone-400 font-bold uppercase tracking-widest text-xs">Escaneando Sistema...</p>
                        </div>
                    </div>
                ) : error ? (
                    <div className="p-8 bg-red-50 border-2 border-red-100 rounded-3xl flex items-center gap-4 text-red-600">
                        <AlertCircle className="w-8 h-8" />
                        <div>
                            <p className="font-black uppercase italic">Error de Conexión</p>
                            <p className="text-sm font-medium">{error}</p>
                        </div>
                    </div>
                ) : (
                    <>
                        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                            <div className="bg-white p-6 rounded-3xl border-2 border-stone-100 shadow-sm group hover:border-emerald-200 transition-colors">
                                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 group-hover:text-emerald-500 transition-colors">Database</p>
                                <div className="flex items-center gap-2 mt-1">
                                    <div className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse" />
                                    <p className="text-2xl font-black text-stone-900">{data?.databaseStatus}</p>
                                </div>
                            </div>
                            
                            <div className="bg-white p-6 rounded-3xl border-2 border-stone-100 shadow-sm">
                                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400">Atractivos</p>
                                <p className="text-3xl font-black text-stone-900 mt-1">{data?.totalAtractivos}</p>
                            </div>

                            <div className="bg-white p-6 rounded-3xl border-2 border-stone-100 shadow-sm">
                                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400">Servicios</p>
                                <p className="text-3xl font-black text-stone-900 mt-1">{data?.totalServicios}</p>
                            </div>
                        </div>

                        <div className="bg-white rounded-3xl border-2 border-stone-100 shadow-sm overflow-hidden">
                            <div className="p-6 border-b border-stone-100 bg-stone-50/50 flex items-center justify-between">
                                <h3 className="font-black uppercase tracking-tighter text-lg italic text-stone-800">Directorio de Rutas Activas</h3>
                                <span className="text-[10px] font-bold text-stone-400">Total: {data?.routes.length}</span>
                            </div>
                            
                            <div className="divide-y divide-stone-100 max-h-[500px] overflow-y-auto">
                                {data?.routes.map((route, i) => (
                                    <div key={i} className="p-4 hover:bg-stone-50 transition-colors flex items-center justify-between group">
                                        <div className="flex items-center gap-4">
                                            <div className="w-10 h-10 rounded-xl bg-stone-100 flex items-center justify-center group-hover:bg-white transition-colors">
                                                {getTypeIcon(route.type)}
                                            </div>
                                            <div>
                                                <p className="font-bold text-stone-900 text-sm leading-none">{route.nombre}</p>
                                                <code className="text-[10px] text-stone-400 font-mono mt-1 block">/{route.type === 'Atractivo' ? 'atractivos' : 'servicios'}/{route.slug}</code>
                                            </div>
                                        </div>
                                        
                                        <Link 
                                            href={route.type === 'Atractivo' ? `/atractivos/${route.slug}` : `/servicios/${route.slug}`}
                                            className="opacity-0 group-hover:opacity-100 bg-white border-2 border-stone-200 p-2 rounded-lg hover:border-emerald-500 hover:text-emerald-500 transition-all"
                                        >
                                            <ArrowRight className="w-4 h-4" />
                                        </Link>
                                    </div>
                                ))}
                            </div>
                        </div>
                    </>
                )}
            </div>
        </div>
    );
}
