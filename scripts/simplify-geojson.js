#!/usr/bin/env node
/**
 * Script para simplificar el GeoJSON de la Ruta 7
 * Objetivo: Reducir de 21k puntos a ~500-1000 puntos manteniendo la forma de las curvas
 * 
 * Uso: node scripts/simplify-geojson.js
 */

const fs = require('fs');
const path = require('path');

const INPUT_FILE = path.join(__dirname, '../samaipata-web/public/ruta7-abc.json');
const OUTPUT_FILE = path.join(__dirname, '../samaipata-web/public/ruta7-abc-simplified.json');

// Algoritmo de simplificación de Douglas-Peucker
function simplifyLine(coords, tolerance) {
  if (coords.length <= 2) return coords;
  
  let maxDist = 0;
  let maxIndex = 0;
  
  const start = coords[0];
  const end = coords[coords.length - 1];
  
  for (let i = 1; i < coords.length - 1; i++) {
    const dist = perpendicularDistance(coords[i], start, end);
    if (dist > maxDist) {
      maxDist = dist;
      maxIndex = i;
    }
  }
  
  if (maxDist > tolerance) {
    const left = simplifyLine(coords.slice(0, maxIndex + 1), tolerance);
    const right = simplifyLine(coords.slice(maxIndex), tolerance);
    return left.slice(0, -1).concat(right);
  }
  
  return [start, end];
}

function perpendicularDistance(point, lineStart, lineEnd) {
  const x = point[0], y = point[1];
  const x1 = lineStart[0], y1 = lineStart[1];
  const x2 = lineEnd[0], y2 = lineEnd[1];
  
  const dx = x2 - x1;
  const dy = y2 - y1;
  
  if (dx === 0 && dy === 0) {
    return Math.sqrt(Math.pow(x - x1, 2) + Math.pow(y - y1, 2));
  }
  
  const t = ((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy);
  
  let closestX, closestY;
  if (t < 0) {
    closestX = x1;
    closestY = y1;
  } else if (t > 1) {
    closestX = x2;
    closestY = y2;
  } else {
    closestX = x1 + t * dx;
    closestY = y1 + t * dy;
  }
  
  return Math.sqrt(Math.pow(x - closestX, 2) + Math.pow(y - closestY, 2));
}

console.log('📄 Cargando GeoJSON original...');
const rawData = JSON.parse(fs.readFileSync(INPUT_FILE, 'utf8'));

console.log('🛣️  Simplificando geometría de la carretera...');
const roadFeature = rawData.features.find(f => f.properties?.type === 'carretera');

if (roadFeature && roadFeature.geometry?.type === 'LineString') {
  const originalCoords = roadFeature.geometry.coordinates;
  console.log(`   Puntos originales: ${originalCoords.length}`);
  
  // Simplificar con tolerancia de ~50 metros (en coordenadas approximates)
  const tolerance = 0.0005; 
  const simplifiedCoords = simplifyLine(originalCoords, tolerance);
  
  console.log(`   Puntos simplificados: ${simplifiedCoords.length}`);
  console.log(`   Reducción: ${((1 - simplifiedCoords.length / originalCoords.length) * 100).toFixed(1)}%`);
  
  roadFeature.geometry.coordinates = simplifiedCoords;
}

// Conservar retenes y estaciones (no simplificamos puntos)
const retenes = rawData.features.filter(f => f.properties?.type === 'reten');
const estaciones = rawData.features.filter(f => f.properties?.type === 'gasolina');

console.log(`⛽ Estaciones: ${estaciones.length}`);
console.log(`🚧 Retenes: ${retenes.length}`);

// Agregar metadata
rawData.metadata = {
  ...rawData.metadata,
  simplified: true,
  originalCoords: rawData.features.find(f => f.properties?.type === 'carretera')?.geometry?.coordinates?.length || 0,
  simplifiedCoords: roadFeature?.geometry?.coordinates?.length || 0,
  generatedAt: new Date().toISOString()
};

fs.writeFileSync(OUTPUT_FILE, JSON.stringify(rawData, null, 2));

const outputSize = fs.statSync(OUTPUT_FILE).size;
console.log(`\n✅ Guardado: ${OUTPUT_FILE}`);
console.log(`   Tamaño: ${(outputSize / 1024).toFixed(1)} KB`);