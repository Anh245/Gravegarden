# Bảng khung hình Gravegarden

## Thứ tự khung hình

Đọc mỗi hàng từ trái sang phải. Mỗi hàng có bốn khung hình.

| Hàng từ trên xuống | Quái và boss | Công trình phòng thủ |
| --- | --- | --- |
| 1 | Đi sang phải. Lật ngang khi đi sang trái. | Idle. |
| 2 | Đi xuống, thấy mặt trước. | Attack. Chuẩn bị, khai hỏa, giật lùi, hồi vị. |
| 3 | Đi lên, thấy lưng. | |
| 4 | Attack. Chuẩn bị, ra đòn, theo đà, hồi vị. | |
| 5 | Death. Choáng, khuỵu, gục, kết thúc. | |

Quái có thể dùng khung đi đầu tiên làm dáng đứng tạm. Ảnh chưa có chuỗi Idle riêng cho quái và boss. Khi làm clip, lặp chuyển động đi và Idle của tháp. Death phát một lần.

## Vị trí cắt

Các tọa độ tính từ góc trên trái của PNG. Biên ngoài của mỗi bảng là 0 và chiều rộng hoặc chiều cao ảnh. Khi nhập Rect vào Unity, đổi sang gốc dưới trái bằng `y = chiều cao ảnh - mép dưới của ô`. Căn pivot từng khung theo điểm chạm đất của quái hoặc cùng một điểm trên đế tháp để tránh giật.

| PNG | Kích thước | Đường chia cột X | Đường chia hàng Y |
| --- | --- | --- | --- |
| EmberScarab.png | 1262 × 1246 | 316, 631, 946 | 249, 498, 748, 997 |
| AshRevenant.png | 1122 × 1402 | 280, 561, 842 | 280, 561, 841, 1122 |
| AshWarden.png | 1122 × 1402 | 280, 561, 842 | 280, 561, 841, 1112 |
| AshFan.png | 1774 × 887 | 444, 887, 1330 | 444 |
| CinderMortar.png | 1774 × 887 | 444, 887, 1330 | 444 |
| FrostHare.png | 1122 × 1402 | 280, 561, 842 | 280, 561, 841, 1122 |
| VeiledShade.png | 1122 × 1402 | 280, 561, 842 | 280, 561, 841, 1122 |
| Bellkeeper.png | 1122 × 1402 | 280, 556, 841 | 280, 561, 841, 1122 |
| FrostSpire.png | 1774 × 887 | 444, 887, 1330 | 444 |
| RuneNetTower.png | 1774 × 887 | 444, 887, 1330 | 444 |

Ở hai bảng boss, dùng các tọa độ trên thay cho đường chia đều. Kiểm tra viền bán trong suốt ở các khung tan biến của Bellkeeper khi đặt trên nền game. Các PNG là bản vẽ nguồn, chưa được cấu hình Sprite Mode, Animation Clip hay Animator trong Unity.
