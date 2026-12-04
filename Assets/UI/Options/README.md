# Sistema de Opciones Mejorado - Unity URP

## 📋 Descripción

Sistema completo de opciones para videojuegos en Unity con soporte para URP (Universal Render Pipeline). Incluye configuraciones gráficas avanzadas y control completo de audio.

## ✨ Características

### Opciones Gráficas
- ✅ Calidad gráfica (Low, Medium, High, Ultra)
- ✅ Resolución de pantalla
- ✅ Modo pantalla completa
- ✅ VSync
- ✅ Anti-Aliasing (MSAA: Off, 2x, 4x, 8x)
- ✅ Calidad de sombras (Disabled, Hard Only, All)

### Opciones de Audio
- ✅ Volumen Master
- ✅ Volumen de Música
- ✅ Volumen de Efectos
- ✅ Volumen de Voces
- ✅ Volumen de Interfaz

## 🚀 Instalación

### 1. Configurar UI Toolkit Document

1. En tu GameObject de Options, asegúrate de tener un componente `UIDocument`
2. Asigna el archivo `OptionsMenu.uxml` al campo "Source Asset" del UIDocument
3. Si deseas usar los estilos, asigna `OptionsMenu.uss` en el UXML

### 2. Configurar el Script

1. Agrega el componente `OptionsView` a tu GameObject de Options
2. El script heredará automáticamente del sistema BaseView existente

### 3. Configurar AudioManager

El sistema ya está integrado con tu `AudioManager` existente. Asegúrate de que:
- AudioManager esté presente en la escena
- Tenga configurado el AudioMixer correctamente
- Las categorías coincidan con `AudioCategory.Generated.cs`

### 4. Configurar URP (Opcional)

Si deseas control total sobre MSAA:
1. Ve a tu Universal Render Pipeline Asset
2. Asegúrate de que MSAA esté habilitado en las opciones
3. El script ajustará automáticamente los valores

## 📝 Uso

### En el Editor

1. **Crear GameObject de Options:**
   ```
   Hierarchy → Create Empty → Rename to "Options"
   ```

2. **Agregar Componentes:**
   - Add Component → UI Toolkit → UI Document
   - Add Component → Options View

3. **Configurar UIDocument:**
   - Source Asset: `OptionsMenu.uxml`

4. **Agregar al Controller:**
   - Asegúrate de que Options esté como hijo del GameObject que tiene el `Controller`
   - El sistema ya está integrado con tu arquitectura de navegación

### Personalización de UI

#### Modificar el UXML
Edita `Assets/UI/UXML/OptionsMenu.uxml` para cambiar la estructura:

```xml
<!-- Ejemplo: Agregar nueva opción -->
<ui:VisualElement class="option-row">
    <ui:Label text="Nueva Opción:" class="option-label" />
    <ui:Toggle name="MiToggle" class="option-toggle" />
</ui:VisualElement>
```

#### Modificar los Estilos
Edita `Assets/UI/Styles/OptionsMenu.uss` para cambiar colores, tamaños, etc:

```css
.section-title {
    font-size: 28px;
    color: rgb(255, 200, 100); /* Cambia este color */
}
```

## 🔧 Funciones Adicionales

### URPSettingsHelper

Utilidades adicionales para configuraciones avanzadas:

```csharp
// Detectar calidad recomendada según hardware
int recommendedQuality = URPSettingsHelper.DetectRecommendedQuality();
QualitySettings.SetQualityLevel(recommendedQuality);

// Obtener información del sistema
string systemInfo = URPSettingsHelper.GetSystemInfo();
Debug.Log(systemInfo);

// Resetear todas las opciones
URPSettingsHelper.ResetToDefaults();

// Configurar distancia de sombras
URPSettingsHelper.SetShadowDistance(150f);
```

## 🎮 Integración con el Sistema Existente

El sistema se integra perfectamente con tu arquitectura:

- **Controller**: Usa `controller.Prev()` para volver al menú anterior
- **Notifications**: Muestra notificaciones al aplicar cambios
- **AudioManager**: Control directo del sistema de audio existente
- **BaseView**: Hereda de tu sistema base de vistas

## 📦 Archivos Creados

```
Assets/
├── UI/
│   ├── Code/
│   │   └── Options/
│   │       ├── OptionsView.cs (modificado)
│   │       └── URPSettingsHelper.cs (nuevo)
│   ├── UXML/
│   │   └── OptionsMenu.uxml (nuevo)
│   └── Styles/
│       └── OptionsMenu.uss (nuevo)
```

## 🛠️ Personalización Avanzada

### Agregar Nueva Opción Gráfica

1. **En OptionsView.cs:**
```csharp
// Agregar UI Element
private Toggle miNuevaOpcion => GetElement<Toggle>("MiNuevaOpcion");

// En RegisterCallbacks()
miNuevaOpcion.RegisterValueChangedCallback(OnMiNuevaOpcionChanged);

// Crear callback
private void OnMiNuevaOpcionChanged(ChangeEvent<bool> evt)
{
    // Tu lógica aquí
    PlayerPrefs.SetInt("MiOpcion", evt.newValue ? 1 : 0);
}
```

2. **En OptionsMenu.uxml:**
```xml
<ui:VisualElement class="option-row">
    <ui:Label text="Mi Nueva Opción:" class="option-label" />
    <ui:Toggle name="MiNuevaOpcion" class="option-toggle" />
</ui:VisualElement>
```

### Agregar Nuevo Canal de Audio

1. Edita `AudioCategory.Generated.cs` usando la ventana del editor
2. Agrega el slider en el UXML
3. Agrega la referencia y callbacks en OptionsView.cs siguiendo el patrón existente

## 💡 Mejores Prácticas

1. **PlayerPrefs**: Todas las configuraciones se guardan automáticamente
2. **Apply Button**: Los cambios de resolución se aplican al presionar "Apply"
3. **Audio en Tiempo Real**: Los cambios de audio se aplican inmediatamente
4. **Validación**: El sistema valida automáticamente los valores de entrada

## 🐛 Solución de Problemas

### Los sliders de audio no funcionan
- Verifica que AudioManager esté en la escena
- Confirma que el AudioMixer esté configurado correctamente
- Revisa que las categorías en AudioCategory.cs coincidan

### Anti-Aliasing no se aplica
- Asegúrate de que URP esté correctamente configurado en Project Settings
- Verifica que el Quality Level actual soporte MSAA
- Revisa que el URP Asset tenga MSAA habilitado

### UI no se muestra
- Confirma que el UXML esté asignado al UIDocument
- Verifica que todos los nombres de elementos coincidan exactamente
- Revisa la consola por errores de UI Toolkit

## 📚 Referencias

- [Unity UI Toolkit Documentation](https://docs.unity3d.com/Manual/UIElements.html)
- [URP Documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest)
- Tu AudioManager existente en `Assets/Shared/Code/Runtime/AudioManager.cs`

## 📄 Licencia

Parte de tu proyecto Unity - Template Básico

---

**Creado para Unity con URP** 🎮✨
