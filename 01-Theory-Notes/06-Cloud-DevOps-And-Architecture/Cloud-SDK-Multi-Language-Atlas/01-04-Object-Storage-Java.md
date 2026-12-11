[⬅️ Предишна: 01-03. JavaScript Имплементация](01-03-Object-Storage-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-00. Message Queues Теория](02-00-Message-Queues-Theory.md)

---

# ☕ 01-04. Java Имплементация (`software.amazon.awssdk:s3` & `azure-storage-blob`)

## 1. Зависимости (`pom.xml` / Maven)
```xml
<dependency>
    <groupId>software.amazon.awssdk</groupId>
    <artifactId>s3</artifactId>
    <version>2.25.0</version>
</dependency>
<dependency>
    <groupId>com.azure</groupId>
    <artifactId>azure-storage-blob</artifactId>
    <version>12.26.0</version>
</dependency>
<dependency>
    <groupId>com.azure</groupId>
    <artifactId>azure-identity</artifactId>
    <version>1.12.0</version>
</dependency>
```

---

## 2. 🟠 Amazon S3 с AWS SDK for Java 2.x
```java
import software.amazon.awssdk.core.sync.RequestBody;
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.s3.S3Client;
import software.amazon.awssdk.services.s3.model.GetObjectRequest;
import software.amazon.awssdk.services.s3.model.PutObjectRequest;
import software.amazon.awssdk.services.s3.presigner.S3Presigner;
import software.amazon.awssdk.services.s3.presigner.model.GetObjectPresignRequest;

import java.nio.file.Path;
import java.time.Duration;

public class AwsS3StorageService {
    private final S3Client s3Client = S3Client.builder()
            .region(Region.EU_CENTRAL_1)
            .build();

    public void uploadFile(String bucket, String key, Path filePath, String contentType) {
        PutObjectRequest request = PutObjectRequest.builder()
                .bucket(bucket)
                .key(key)
                .contentType(contentType)
                .build();

        s3Client.putObject(request, RequestBody.fromFile(filePath));
    }

    public byte[] downloadBytes(String bucket, String key) {
        GetObjectRequest request = GetObjectRequest.builder()
                .bucket(bucket)
                .key(key)
                .build();

        return s3Client.getObjectAsBytes(request).asByteArray();
    }

    public String generatePresignedUrl(String bucket, String key, Duration duration) {
        try (S3Presigner presigner = S3Presigner.builder().region(Region.EU_CENTRAL_1).build()) {
            GetObjectPresignRequest presignRequest = GetObjectPresignRequest.builder()
                    .signatureDuration(duration)
                    .getObjectRequest(r -> r.bucket(bucket).key(key))
                    .build();

            return presigner.presignGetObject(presignRequest).url().toString();
        }
    }
}
```

---

## 3. 🔵 Azure Blob Storage с `com.azure:azure-storage-blob`
```java
import com.azure.core.util.BinaryData;
import com.azure.identity.DefaultAzureCredentialBuilder;
import com.azure.storage.blob.BlobClient;
import com.azure.storage.blob.BlobServiceClient;
import com.azure.storage.blob.BlobServiceClientBuilder;
import com.azure.storage.blob.models.BlobHttpHeaders;
import com.azure.storage.blob.models.UserDelegationKey;
import com.azure.storage.blob.sas.BlobSasPermission;
import com.azure.storage.blob.sas.BlobServiceSasSignatureValues;

import java.time.OffsetDateTime;

public class AzureBlobStorageService {
    private final BlobServiceClient serviceClient = new BlobServiceClientBuilder()
            .endpoint("https://windows.net")
            .credential(new DefaultAzureCredentialBuilder().build())
            .buildClient();

    public void uploadBytes(String container, String blobName, byte[] data, String contentType) {
        BlobClient blobClient = serviceClient.getBlobContainerClient(container).getBlobClient(blobName);
        blobClient.upload(BinaryData.fromBytes(data), true);
        blobClient.setHttpHeaders(new BlobHttpHeaders().setContentType(contentType));
    }

    public byte[] downloadBytes(String container, String blobName) {
        BlobClient blobClient = serviceClient.getBlobContainerClient(container).getBlobClient(blobName);
        return blobClient.downloadContent().toBytes();
    }

    public String generateUserDelegationSasUrl(String container, String blobName, long minutes) {
        OffsetDateTime startsOn = OffsetDateTime.now();
        OffsetDateTime expiresOn = startsOn.plusMinutes(minutes);

        UserDelegationKey key = serviceClient.getUserDelegationKey(startsOn, expiresOn);
        BlobClient blobClient = serviceClient.getBlobContainerClient(container).getBlobClient(blobName);

        BlobSasPermission permission = new BlobSasPermission().setReadPermission(true);
        BlobServiceSasSignatureValues values = new BlobServiceSasSignatureValues(expiresOn, permission)
                .setStartTime(startsOn);

        String sasToken = blobClient.generateUserDelegationSas(values, key);
        return blobClient.getBlobUrl() + "?" + sasToken;
    }
}
```

---

## 4. Java Cheat Sheet

| Операция | 🟠 `S3Client` (AWS SDK 2.x) | 🔵 `BlobClient` (Azure SDK) |
| :--- | :--- | :--- |
| **Builder** | `S3Client.builder().region(...).build()` | `new BlobServiceClientBuilder()...buildClient()` |
| **Качване** | `s3.putObject(req, RequestBody.fromBytes(b))` | `blob.upload(BinaryData.fromBytes(b), true)` |
| **Сваляне** | `s3.getObjectAsBytes(req).asByteArray()` | `blob.downloadContent().toBytes()` |
| **Pre-Signed** | `S3Presigner.presignGetObject(...)` | `blob.generateUserDelegationSas(vals, key)` |

---

[⬅️ Предишна: 01-03. JavaScript Имплементация](01-03-Object-Storage-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-00. Message Queues Теория](02-00-Message-Queues-Theory.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
