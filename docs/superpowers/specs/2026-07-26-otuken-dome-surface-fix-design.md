# Faz 8 Ötüken Kubbesi Görsel Yüzey Düzeltmesi

## Amaç

Ötüken Ana kubbesinin görünen yüzeyi, GPU düşmanların geçemediği fiziksel sınır ve kuşatma temas yüzeyi aynı dünya yarıçapını kullanacak. Farklı düşman `groundYOffset` ve hareket hızları bu sözleşmeyi değiştirmeyecek.

## Kök nedenler

1. Genel sphere obstacle kaçınması collider yarıçapına sabit `2` birim ekliyor. Yumuşak kuvvet nedeniyle düşmanın durduğu mesafe hızına göre değişiyor ve mevcut `4..5` kuşatma kabuğunun dışında kalabiliyor.
2. `OtukenDome.ApplySiege` kesin filtresi üç boyutlu `sqrMagnitude` kullanıyor; GPU hareketi ve radius sorgusu ise XZ düzleminde çalışıyor.
3. Prefab kökündeki Unity primitive sphere mesh yarıçapı `0.5`, collider yarıçapı `1`. Kök `otukenDomeRadius` ile ölçeklenince görünen yarıçap collider yarıçapının yarısında kalıyor.

`SafeZoneEnemyRepeller` mevcut bir güvenlik ağı örneğidir: içeri sızan CPU düşmanı dışarı taşır, GPU düşmanına radial knockback uygular. Bu desen yön hesabı için referanstır; fakat periyodik knockback düşmanı kesin yüzeye sabitlemediğinden kubbe çözümünün kendisi olamaz.

## Seçilen mimari

### 1. Kubbeye özel sert sphere obstacle

`EnemyGPUManager.ObstacleData.shapeType` sözleşmesine `2 = HardSphere` eklenir. `EnemyObstacleProvider`, `Wall` tag'li bir `SphereCollider` toplarken yalnız bu obstacle için `HardSphere` üretir. Normal sphere ve box obstacle davranışları değişmez.

Compute shader'a `HardObstacleConstraint` kernel'i eklenir ve `TargetAndMove` sonrasında, GPU readback öncesinde çalıştırılır. Kernel aktif düşmanın XZ konumu sert kürenin içindeyse konumu yarıçap üzerine projeler; Y değerini korur. Böylece hareket adımı sınırı aşsa bile frame sonunda düşman merkezi görünür yüzeyde kalır. Merkezle tam çakışma durumunda deterministik `+X` yönü kullanılır.

`HardSphere`, genel `ObstacleAvoidance` yumuşak kuvvetine girmez. Böylece sabit iki birimlik kaçınma tamponu kubbenin temas noktasını dışarı taşımaz. Diğer obstacle türleri mevcut kuvvetlerini aynen korur.

### 2. XZ temas sözleşmesi

Kubbe temas filtresi için Unity'den bağımsız bir `OtukenDomeGeometry.IsInContactShellXZ` yardımcı fonksiyonu eklenir. Fonksiyon X/Z farklarını, iç yarıçapı ve dış yarıçapı alır; sınırları dahil ederek kare mesafe karşılaştırması yapar.

GPU ve CPU kuşatma dalları aynı yardımcıyı kullanır. Y koordinatı API'ye hiç verilmediği için `groundYOffset` temas sonucunu etkileyemez. Mevcut temas bandı `radius..radius + contactBand` olarak kalır; sert constraint düşmanı tam `radius` üzerine getirdiği için doğal yaklaşma kuşatmayı başlatır.

### 3. Görsel, collider ve veri yarıçapı eşlemesi

Prefab kökü taşıyıcı olarak kalır. MeshFilter ve MeshRenderer, `Visual` adlı child'a taşınır; primitive sphere'ın `0.5` yarıçapını unit yarıçapa çevirmek için `Visual.localScale = 2` kullanılır. `DomeCollider` child'ının `SphereCollider.radius = 1` sözleşmesi korunur.

Runtime kök ölçeği yine `Vector3.one * otukenDomeRadius` olur. Sonuçta görsel yarıçap, collider yarıçapı, obstacle yarıçapı ve kuşatma iç yarıçapı aynı değerdir.

## Veri akışı

1. `OtukenDome` prefabı `otukenDomeRadius` ile ölçekler.
2. `EnemyObstacleProvider`, aktif `Wall` collider'ından dünya merkezini ve yarıçapı okuyup `HardSphere` obstacle üretir.
3. Genel GPU hareketi düşmanı hedefe doğru ilerletir.
4. `HardObstacleConstraint`, içeri geçmiş konumu XZ düzleminde yüzeye projeler.
5. GPU readback proxy konumunu günceller.
6. `OtukenDome.ApplySiege`, XZ temas kabuğundaki proxy'yi sayar; kubbe hasarı ve Burn uygular.
7. Kubbe yıkılınca prefab inactive olur; provider'ın mevcut yenileme döngüsünde HardSphere obstacle listeden düşer.

## Hata ve sınır davranışları

- Sıfır veya negatif obstacle yarıçapı constraint üretmez.
- Ölü düşman slotları işlenmez.
- Düşman tam merkezdeyse NaN üretmek yerine deterministik dış yön kullanılır.
- Birden fazla sert sphere çakışırsa kernel listedeki her constraint'i sırayla uygular; Faz 8 açık-arena kapsamı kubbelerin rota soft-lock kontrolünü içermez.
- Kubbe yıkımı ile obstacle buffer yenilemesi arasındaki mevcut en fazla `0.5s` gecikme korunur.
- SafeZone, kule, oyuncu ve box obstacle davranışları değiştirilmez.

## Test ve doğrulama

TDD sırası:

1. `OtukenDomeGeometry` için RED EditMode testleri: iç/dış sınırlar dahil, kabuk dışı ret ve Y'den bağımsız çağrı sözleşmesi.
2. `HardObstacleConstraint` için RED EditMode compute testi: iç noktayı yüzeye projeler, dış noktayı değiştirmez, Y'yi korur.
3. Minimal C# ve compute implementasyonu ile hedef testleri GREEN yapılır.
4. Prefab EditMode doğrulaması: `Visual` ve `DomeCollider` dünya yarıçapları aynı; collider trigger ve `Wall` tag'i korunmuş.
5. Fresh UnityMCP derleme kontrolü ve tüm EditMode suite.
6. PlayMode entegrasyonu: obstacle listesinde kubbe `shapeType=2`, yarıçap `otukenDomeRadius`; doğal hareket/readback sonunda düşman XZ mesafesi yüzeyde; reflection ile konum yerleştirmeden kubbe HP ve Burn kaydı değişir.

## Kapsam dışı

- Rota geçerliliği, pathfinding, ghost yerleştirme reddi ve yeni hedef tipi.
- SafeZone repeller refactor'ı.
- Genel obstacle kuvvetlerinin yeniden balanslanması.
- Kubbe HP, Burn ve respawn balans değerlerinin değiştirilmesi.
