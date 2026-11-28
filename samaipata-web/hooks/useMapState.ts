import { useState, useEffect } from 'react';

interface FlyToLocation {
  lat: number;
  lng: number;
}

export function useMapState() {
  const [mounted, setMounted] = useState(false);
  const [flyToCenter, setFlyToCenter] = useState<FlyToLocation | null>(null);
  const [showPanel, setShowPanel] = useState(true);
  const [mapKey, setMapKey] = useState(0);

  useEffect(() => {
    setMounted(true);
  }, []);

  const remountMap = () => setMapKey((k) => k + 1);

  const flyTo = (lat: number, lng: number) => {
    setFlyToCenter({ lat, lng });
  };

  return {
    mounted,
    flyToCenter,
    showPanel,
    setShowPanel,
    mapKey,
    remountMap,
    flyTo,
  };
}
