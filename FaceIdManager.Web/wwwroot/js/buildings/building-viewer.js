import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

const viewers = new WeakMap();

const COLORS = {
    Closed: 0x64748b,
    Open: 0x22c55e,
    Opening: 0xf59e0b,
    Closing: 0xf59e0b,
    Locked: 0xef4444,
    Error: 0xdc2626,
    Inactive: 0x475569
};

function getValue(object, camelCase, pascalCase) {
    return object?.[camelCase] ?? object?.[pascalCase];
}

function getDoorColor(state, isActive = true) {
    if (!isActive) {
        return COLORS.Inactive;
    }

    return COLORS[state] ?? COLORS.Closed;
}

function createMarker(accessPoint, node, viewer, manualPosition = null) {
    const id = getValue(accessPoint, 'id', 'Id');
    const name = getValue(accessPoint, 'name', 'Name') ?? 'Access point';
    const isActive = getValue(accessPoint, 'isActive', 'IsActive') ?? true;

    const marker = new THREE.Group();

    marker.userData.accessPointId = id;
    marker.userData.name = name;

    const color = getDoorColor('Closed', isActive);

    const sphere = new THREE.Mesh(
        new THREE.SphereGeometry(viewer.markerScale, 20, 20),
        new THREE.MeshStandardMaterial({
            color,
            emissive: color,
            emissiveIntensity: 0.35
        })
    );

    const ring = new THREE.Mesh(
        new THREE.TorusGeometry(
            viewer.markerScale * 1.8,
            viewer.markerScale * 0.12,
            8,
            32
        ),
        new THREE.MeshBasicMaterial({ color })
    );

    ring.rotation.x = Math.PI / 2;

    sphere.userData.accessPointId = id;
    ring.userData.accessPointId = id;

    marker.add(sphere, ring);

    const worldPosition = new THREE.Vector3();

    if (manualPosition) {
        worldPosition.copy(manualPosition);
    } else {
        node.updateWorldMatrix(true, false);
        node.getWorldPosition(worldPosition);
    }

    marker.position.copy(worldPosition);
    marker.position.y += viewer.markerScale * 2.5;

    viewer.scene.add(marker);
    viewer.markers.set(Number(id), marker);
}

function updateMarkerColor(marker, color) {
    marker.traverse((child) => {
        if (!child.isMesh) {
            return;
        }

        child.material.color.setHex(color);

        if (child.material.emissive) {
            child.material.emissive.setHex(color);
        }
    });
}

function disposeObject3D(root) {
    const disposedGeometries = new Set();
    const disposedMaterials = new Set();
    const disposedTextures = new Set();

    root.traverse((object) => {
        if (object.geometry && !disposedGeometries.has(object.geometry)) {
            disposedGeometries.add(object.geometry);
            object.geometry.dispose();
        }

        if (!object.material) {
            return;
        }

        const materials = Array.isArray(object.material)
            ? object.material
            : [object.material];

        for (const material of materials) {
            if (!material || disposedMaterials.has(material)) {
                continue;
            }

            disposedMaterials.add(material);

            for (const value of Object.values(material)) {
                if (value?.isTexture && !disposedTextures.has(value)) {
                    disposedTextures.add(value);
                    value.dispose();
                }
            }

            material.dispose();
        }
    });
}

export async function initialize(container, modelUrl, accessPoints, dotNetHelper) {
    console.log('[3D VIEWER] Received container:', container);
    console.log('[3D VIEWER] Container type:', typeof container);
    console.log('[3D VIEWER] Is DOM element:', container instanceof HTMLElement);
    console.log('[3D VIEWER] Is connected:', container?.isConnected);

    if (!(container instanceof HTMLElement)) {
        throw new Error('Invalid 3D viewer container: expected an HTMLElement.');
    }

    dispose(container);

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x111827);

    const camera = new THREE.PerspectiveCamera(
        45,
        container.clientWidth / container.clientHeight,
        0.1,
        1000
    );

    const renderer = new THREE.WebGLRenderer({
        antialias: true,
        alpha: false
    });

    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.setSize(container.clientWidth, container.clientHeight);
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1;

    renderer.domElement.style.display = 'block';
    renderer.domElement.style.width = '100%';
    renderer.domElement.style.height = '100%';

    container.appendChild(renderer.domElement);

    const ambientLight = new THREE.AmbientLight(0xffffff, 1.8);
    scene.add(ambientLight);

    const directionalLight = new THREE.DirectionalLight(0xffffff, 2.5);
    directionalLight.position.set(10, 15, 10);
    scene.add(directionalLight);

    const controls = new OrbitControls(camera, renderer.domElement);

    controls.enableDamping = true;
    controls.dampingFactor = 0.05;
    controls.minDistance = 1;
    controls.maxDistance = 300;
    controls.maxPolarAngle = Math.PI * 0.9;

    const viewer = {
        scene,
        camera,
        renderer,
        controls,
        markers: new Map(),
        dotNetHelper,
        markerScale: 0.1,
        selectedMarker: null,
        animationFrame: null,
        resizeObserver: null,
        onPointerDown: null,
        isDisposed: false
    };

    viewers.set(container, viewer);

    try {
        const loader = new GLTFLoader();

        const gltf = await loader.loadAsync(modelUrl);

        if (viewer.isDisposed) {
            disposeObject3D(gltf.scene);
            return;
        }

        const model = gltf.scene;

        scene.add(model);
        model.updateMatrixWorld(true);

        // Определяем размеры модели для настройки камеры и маркеров.
        const boundingBox = new THREE.Box3().setFromObject(model);
        const size = boundingBox.getSize(new THREE.Vector3());
        const center = boundingBox.getCenter(new THREE.Vector3());

        const maxDimension = Math.max(size.x, size.y, size.z);

        if (maxDimension <= 0) {
            throw new Error('The GLB model has invalid dimensions.');
        }

        viewer.markerScale = maxDimension * 0.012;

        // Настраиваем камеру относительно размеров модели.
        const sphere = boundingBox.getBoundingSphere(new THREE.Sphere());

        camera.position.set(
            center.x + sphere.radius * 1.8,
            center.y + sphere.radius * 1.2,
            center.z + sphere.radius * 1.8
        );

        camera.near = Math.max(sphere.radius / 1000, 0.01);
        camera.far = sphere.radius * 20;
        camera.updateProjectionMatrix();

        controls.target.copy(center);
        controls.update();

        // Размещаем маркеры привязанных и вручную созданных точек.
        for (const accessPoint of accessPoints ?? []) {
            const isMapped = getValue(
                accessPoint,
                'isMappedToModel',
                'IsMappedToModel'
            );

            const nodeName = getValue(
                accessPoint,
                'modelNodeName',
                'ModelNodeName'
            );

            if (isMapped && nodeName) {
                const node = model.getObjectByName(nodeName);

                if (!node) {
                    console.warn(
                        `GLB node "${nodeName}" was not found for access point.`,
                        accessPoint
                    );

                    continue;
                }

                createMarker(accessPoint, node, viewer);
                continue;
            }

            const x = Number(getValue(accessPoint, 'positionX', 'PositionX'));
            const z = Number(getValue(accessPoint, 'positionZ', 'PositionZ'));

            if (!Number.isFinite(x) || !Number.isFinite(z)) {
                console.warn('Access point has invalid X/Z coordinates.', accessPoint);
                continue;
            }

            const manualPosition = new THREE.Vector3(
                x,
                boundingBox.min.y,
                z
            );

            createMarker(accessPoint, null, viewer, manualPosition);
        }

        // Обработка выбора маркера мышью.
        viewer.onPointerDown = async (event) => {
            if (event.button !== 0) {
                return;
            }

            const rect = renderer.domElement.getBoundingClientRect();

            const pointer = new THREE.Vector2(
                ((event.clientX - rect.left) / rect.width) * 2 - 1,
                -((event.clientY - rect.top) / rect.height) * 2 + 1
            );

            const raycaster = new THREE.Raycaster();

            raycaster.setFromCamera(pointer, camera);

            const intersections = raycaster.intersectObjects(
                [...viewer.markers.values()],
                true
            );

            if (intersections.length === 0) {
                return;
            }

            let selectedObject = intersections[0].object;

            while (
                selectedObject &&
                selectedObject.userData.accessPointId === undefined
            ) {
                selectedObject = selectedObject.parent;
            }

            if (!selectedObject) {
                return;
            }

            const accessPointId = selectedObject.userData.accessPointId;

            viewer.selectedMarker = Number(accessPointId);

            if (viewer.dotNetHelper) {
                await viewer.dotNetHelper.invokeMethodAsync(
                    'OnAccessPointSelected',
                    Number(accessPointId)
                );
            }
        };

        renderer.domElement.addEventListener(
            'pointerdown',
            viewer.onPointerDown
        );

        // Автоматически подстраиваем размер сцены под контейнер.
        viewer.resizeObserver = new ResizeObserver(() => {
            const width = container.clientWidth;
            const height = container.clientHeight;

            if (width <= 0 || height <= 0) {
                return;
            }

            camera.aspect = width / height;
            camera.updateProjectionMatrix();

            renderer.setSize(width, height);
        });

        viewer.resizeObserver.observe(container);

        // Основной цикл рендеринга.
        renderer.setAnimationLoop(() => {
            controls.update();
            renderer.render(scene, camera);
        });

    } catch (error) {
        dispose(container);
        throw error;
    }
}

export function updateDoorStates(container, doorStates) {
    const viewer = viewers.get(container);

    if (!viewer) {
        return;
    }

    for (const doorState of doorStates ?? []) {
        const id = getValue(
            doorState,
            'accessPointId',
            'AccessPointId'
        );

        const state = getValue(
            doorState,
            'doorState',
            'DoorState'
        );

        const isActive = getValue(
            doorState,
            'isActive',
            'IsActive'
        );

        const marker = viewer.markers.get(Number(id));

        if (!marker) {
            continue;
        }

        updateMarkerColor(
            marker,
            getDoorColor(state, isActive)
        );
    }
}

export function selectAccessPoint(container, accessPointId) {
    const viewer = viewers.get(container);

    if (!viewer) {
        return;
    }

    const marker = viewer.markers.get(Number(accessPointId));

    if (!marker) {
        return;
    }

    viewer.controls.target.copy(marker.position);
    viewer.controls.update();

    viewer.selectedMarker = Number(accessPointId);
}

export function dispose(container) {
    const viewer = viewers.get(container);

    if (!viewer) {
        return;
    }

    viewer.isDisposed = true;

    viewer.renderer.setAnimationLoop(null);

    if (viewer.onPointerDown) {
        viewer.renderer.domElement.removeEventListener(
            'pointerdown',
            viewer.onPointerDown
        );
    }

    viewer.resizeObserver?.disconnect();
    viewer.controls.dispose();

    disposeObject3D(viewer.scene);

    viewer.renderer.dispose();
    viewer.renderer.forceContextLoss();
    viewer.renderer.domElement.remove();

    viewers.delete(container);
}