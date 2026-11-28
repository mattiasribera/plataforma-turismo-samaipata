declare module 'maplibre-gl-draw' {
  import { IControl, Map as MaplibreMap } from 'maplibre-gl';
  import { Feature, FeatureCollection, GeoJSON, Position } from 'geojson';

  type DrawMode = 'draw_line_string' | 'draw_polygon' | 'draw_point' | 'simple_select' | 'direct_select' | 'static';

  type DrawEventType =
    | 'draw.create'
    | 'draw.delete'
    | 'draw.update'
    | 'draw.render'
    | 'draw.combine'
    | 'draw.uncombine'
    | 'draw.modechange'
    | 'draw.actionable'
    | 'draw.selectionchange';

  interface MapboxDrawControls {
    point?: boolean;
    line_string?: boolean;
    polygon?: boolean;
    trash?: boolean;
    combine_features?: boolean;
    uncombine_features?: boolean;
  }

  interface DrawEvent {
    type: DrawEventType;
    features: Feature[];
    target: MapboxDraw;
  }

  interface DrawActionableState {
    trash: boolean;
    combineFeatures: boolean;
    uncombineFeatures: boolean;
  }

  interface MapboxDrawOptions {
    displayControlsDefault?: boolean;
    keybindings?: boolean;
    touchEnabled?: boolean;
    boxSelect?: boolean;
    clickBuffer?: number;
    touchBuffer?: number;
    controls?: MapboxDrawControls;
    styles?: object[];
    defaultMode?: DrawMode;
    modes?: object;
    userProperties?: boolean;
  }

  class MapboxDraw implements IControl {
    static modes: Record<string, any>;
    static constants: Record<string, any>;

    constructor(options?: MapboxDrawOptions);

    add(geojson: Feature | FeatureCollection): string[];
    get(featureId: string): Feature | undefined;
    getFeatureIdsAt(point: { x: number; y: number }): string[];
    getAll(): FeatureCollection;
    delete(featureIds: string | string[]): this;
    deleteAll(): this;
    set(featureCollection: FeatureCollection): string[];
    trash(): this;
    combineFeatures(): this;
    uncombineFeatures(): this;
    getMode(): DrawMode;
    changeMode(mode: DrawMode, options?: any): this;
    setFeatureProperty(featureId: string, property: string, value: any): this;
    getSelectedIds(): string[];
    getSelected(): FeatureCollection;
    getSelectedPoints(): FeatureCollection;
    getDrawableIds(): string[];
    clearSelectedFeatures(): this;

    onAdd(map: MaplibreMap): HTMLElement;
    onRemove(map: MaplibreMap): void;
  }

  export default MapboxDraw;
}
